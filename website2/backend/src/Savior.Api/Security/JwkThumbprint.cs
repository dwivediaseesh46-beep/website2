using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Savior.Api.Security;

/// <summary>
/// RFC 7638 JWK thumbprint (cnf.jkt) computation for a DPoP proof jwk
/// (EC P-256: crv, x, y; RSA: e, n — lexicographic member order).
/// </summary>
public static class JwkThumbprint
{
    public static string Compute(JsonElement jwk)
    {
        if (jwk.ValueKind != JsonValueKind.Object)
            throw new InvalidDataException("DPoP proof jwk must be a JSON object");

        var members = new List<string>();
        if (jwk.TryGetProperty("kty", out var kty) && kty.ValueKind == JsonValueKind.String && kty.GetString() == "EC")
        {
            if (!jwk.TryGetProperty("crv", out var crv) || crv.ValueKind != JsonValueKind.String) throw new InvalidDataException("EC DPoP jwk requires crv");
            if (!jwk.TryGetProperty("x", out var x) || x.ValueKind != JsonValueKind.String) throw new InvalidDataException("EC DPoP jwk requires x");
            if (!jwk.TryGetProperty("y", out var y) || y.ValueKind != JsonValueKind.String) throw new InvalidDataException("EC DPoP jwk requires y");
            members.Add(crv.GetString()!);
            members.Add(x.GetString()!);
            members.Add(y.GetString()!);
        }
        else if (jwk.TryGetProperty("kty", out var kty2) && kty2.ValueKind == JsonValueKind.String && kty2.GetString() == "RSA")
        {
            if (!jwk.TryGetProperty("e", out var e) || e.ValueKind != JsonValueKind.String) throw new InvalidDataException("RSA DPoP jwk requires e");
            if (!jwk.TryGetProperty("n", out var n) || n.ValueKind != JsonValueKind.String) throw new InvalidDataException("RSA DPoP jwk requires n");
            members.Add(e.GetString()!);
            members.Add(n.GetString()!);
        }
        else
        {
            throw new InvalidDataException("Unsupported DPoP proof JWK type");
        }

        var json = JsonSerializer.Serialize(members);
        using var sha = SHA256.Create();
        var hash = sha.ComputeHash(Encoding.UTF8.GetBytes(json));
        return Convert.ToBase64String(hash).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }
}
