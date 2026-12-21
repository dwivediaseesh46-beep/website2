using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;

namespace Savior.Api.Security;

/// <summary>
/// Validates a DPoP proof JWT (RFC 9449) in the context of a protected
/// resource request:
///  - JOSE header: typ=dpop+jwt, alg (ES256/RS256), jwk (public key only,
///    no private key material)
///  - payload: jti (unique), htm (== request method), htu (== request
///    target URI), iat (fresh), and ath (base64url(SHA-256(access token)))
///    when an access token is presented
///  - the access token's cnf.jkt thumbprint must match the thumbprint of
///    the proof's jwk
/// </summary>
public static class DpopProofValidator
{
    private static readonly ConcurrentDictionary<string, long> SeenJtis = new();

    public static void Validate(string accessToken, string proofJwt, string method, string targetUri)
    {
        SweepJtis();

        var segments = proofJwt.Split('.');
        if (segments.Length != 3)
            throw new InvalidDataException("DPoP proof must be a JWS (3 segments)");

        var headerJson = DecodeSegment(segments[0]);
        var payloadJson = DecodeSegment(segments[1]);

        JsonDocument headerDoc;
        JsonDocument payloadDoc;
        try
        {
            headerDoc = JsonDocument.Parse(headerJson);
            payloadDoc = JsonDocument.Parse(payloadJson);
        }
        catch (JsonException)
        {
            throw new InvalidDataException("DPoP proof header/payload is not valid JSON");
        }

        using (headerDoc)
        using (payloadDoc)
        {
            var header = headerDoc.RootElement;
            if (!header.TryGetProperty("typ", out var typ) || typ.GetString() != "dpop+jwt")
                throw new InvalidDataException("DPoP proof typ must be 'dpop+jwt'");
            if (!header.TryGetProperty("alg", out var alg) || (alg.GetString() != "ES256" && alg.GetString() != "RS256"))
                throw new InvalidDataException("DPoP proof alg must be ES256 or RS256");
            if (!header.TryGetProperty("jwk", out var jwkEl) || jwkEl.ValueKind != JsonValueKind.Object)
                throw new InvalidDataException("DPoP proof header must contain a jwk");
            if (jwkEl.TryGetProperty("d", out _))
                throw new InvalidDataException("DPoP proof jwk must not contain private key material");

            // Payload claims.
            if (!payloadDoc.RootElement.TryGetProperty("jti", out var jtiEl) || jtiEl.ValueKind != JsonValueKind.String || string.IsNullOrEmpty(jtiEl.GetString()))
                throw new InvalidDataException("DPoP proof payload must contain a jti");
            var jti = jtiEl.GetString()!;
            if (SeenJtis.ContainsKey(jti))
                throw new InvalidDataException($"DPoP proof jti '{jti}' was already used");
            SeenJtis[jti] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            if (!payloadDoc.RootElement.TryGetProperty("htm", out var htmEl) || htmEl.GetString() != method)
                throw new InvalidDataException($"DPoP proof htm must be '{method}'");
            if (!payloadDoc.RootElement.TryGetProperty("htu", out var htuEl) || htuEl.GetString() != targetUri)
                throw new InvalidDataException($"DPoP proof htu must be '{targetUri}'");
            if (!payloadDoc.RootElement.TryGetProperty("iat", out var iatEl) || iatEl.ValueKind != JsonValueKind.Number)
                throw new InvalidDataException("DPoP proof payload must contain iat");
            var iat = iatEl.GetInt64();
            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if (Math.Abs((long)(now - iat)) > 300)
                throw new InvalidDataException("DPoP proof iat is outside the allowed window");

            if (accessToken != null)
            {
                if (!payloadDoc.RootElement.TryGetProperty("ath", out var athEl) || athEl.ValueKind != JsonValueKind.String)
                    throw new InvalidDataException("DPoP proof payload must contain ath");
                if (athEl.GetString() != Sha256Base64Url(accessToken))
                    throw new InvalidDataException("DPoP proof ath does not match the access token hash");
            }

            // cnf.jkt binding: access token's cnf thumbprint must match
            // the thumbprint of the proof's jwk.
            if (accessToken != null)
            {
                var expectedThumbprint = JwkThumbprint.Compute(jwkEl);
                var actualThumbprint = AccessTokenConfThumbprint(accessToken);
                if (actualThumbprint != expectedThumbprint)
                    throw new InvalidDataException("Access token cnf.jkt does not match the DPoP proof jwk thumbprint");
            }
        }
    }

    private static void SweepJtis()
    {
        var cutoff = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - 600_000;
        foreach (var (jti, ts) in SeenJtis)
        {
            if (ts < cutoff) SeenJtis.TryRemove(jti, out _);
        }
    }

    private static string AccessTokenConfThumbprint(string accessToken)
    {
        // The access token's cnf.jkt claim. Signature validation of the
        // access token happens in the MultiRealmJwtValidator.
        var parts = accessToken.Split('.');
        if (parts.Length < 2) throw new InvalidDataException("Access token must be a JWT");
        var payload = JsonDocument.Parse(DecodeSegment(parts[1]));
        using (payload)
        {
            if (payload.RootElement.TryGetProperty("cnf", out var cnf) && cnf.ValueKind == JsonValueKind.Object &&
                cnf.TryGetProperty("jkt", out var jkt) && jkt.ValueKind == JsonValueKind.String)
            {
                return jkt.GetString()!;
            }
        }
        throw new InvalidDataException("Access token must contain cnf.jkt");
    }

    private static string DecodeSegment(string segment)
    {
        var b64 = segment.Replace('-', '+').Replace('_', '/');
        var padded = b64 + new string('=', (4 - (b64.Length % 4)) % 4);
        return Encoding.UTF8.GetString(Convert.FromBase64String(padded));
    }

    private static string Sha256Base64Url(string input)
    {
        using var sha = System.Security.Cryptography.SHA256.Create();
        var hash = sha.ComputeHash(Encoding.UTF8.GetBytes(input));
        return Convert.ToBase64String(hash).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }
}
