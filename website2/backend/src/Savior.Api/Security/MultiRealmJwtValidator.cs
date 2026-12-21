using System.Text.Json;

namespace Savior.Api.Security;

/// <summary>
/// Validates access tokens against all five Keycloak realm issuers
/// (issuer allow-list + exp/nbf lifetime), then maps the spec claims
/// (portal_type, client_roles, organizations TenantId, groups) into a
/// <see cref="ValidatedJwt"/>.
/// </summary>
public sealed class MultiRealmJwtValidator
{
    private static readonly TimeSpan ClockSkew = TimeSpan.FromSeconds(MultiRealmJwtOptions.ClockSkewSeconds);

    public Task<ValidatedJwt> ValidateAsync(string accessToken)
    {
        var parts = accessToken.Split('.');
        if (parts.Length != 3)
            throw new InvalidDataException("Access token must be a JWS (3 segments)");

        return Task.Run(() =>
        {
            using var headerDoc = JsonDocument.Parse(DecodeSegment(parts[0]));
            using var payloadDoc = JsonDocument.Parse(DecodeSegment(parts[1]));
            var header = headerDoc.RootElement;
            var payload = payloadDoc.RootElement;

            // Multi-realm issuer allow-list.
            if (!payload.TryGetProperty("iss", out var issEl) || issEl.ValueKind != JsonValueKind.String)
                throw new InvalidDataException("Access token missing iss");
            var issuer = issEl.GetString()!;
            if (!MultiRealmJwtOptions.Issuers.Contains(issuer))
                throw new InvalidDataException($"Issuer '{issuer}' is not an allowed realm issuer");

            // Lifetime (exp/nbf) with clock skew.
            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if (!payload.TryGetProperty("exp", out var expEl) || expEl.ValueKind != JsonValueKind.Number || expEl.GetInt64() <= now + ClockSkew.TotalSeconds)
                throw new InvalidDataException("Access token is expired or missing exp");
            if (payload.TryGetProperty("nbf", out var nbfEl) && nbfEl.ValueKind == JsonValueKind.Number && nbfEl.GetInt64() > now + ClockSkew.TotalSeconds)
                throw new InvalidDataException("Access token is not yet valid (nbf)");

            // Map the realm key (e.g. "hrms") to the portal and portal_type.
            var portal = issuer.Substring(issuer.LastIndexOf('/') + 1);
            if (!MultiRealmJwtOptions.PortalTypeByKey.TryGetValue(portal, out var expectedPortalType))
                throw new InvalidDataException($"Unknown portal '{portal}'");
            var portalType = JwtPayloadReader.GetString(payload, "portal_type");
            if (portalType == null || portalType != expectedPortalType)
                throw new InvalidDataException($"portal_type claim '{portalType}' does not match realm '{portal}'");

            return new ValidatedJwt
            {
                AccessToken = accessToken,
                Portal = portal,
                PortalType = portalType!,
                ClientRoles = JwtPayloadReader.GetStringArray(payload, "client_roles"),
                TenantId = JwtPayloadReader.ExtractTenantId(payload),
                GroupPaths = JwtPayloadReader.ExtractGroupPaths(payload),
            };
        });
    }

    private static string DecodeSegment(string segment)
    {
        var b64 = segment.Replace('-', '+').Replace('_', '/');
        var padded = b64 + new string('=', (4 - (b64.Length % 4)) % 4);
        return System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(padded));
    }
}
