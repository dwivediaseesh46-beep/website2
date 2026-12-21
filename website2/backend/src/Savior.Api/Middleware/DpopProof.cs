using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Savior.Api.Middleware;

public static class DpopProof
{
    public static string Generate(string audience)
    {
        using var ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var header = new Dictionary<string, object> { ["alg"] = "ES256", ["kid"] = "dpop-key" };
        var now = DateTimeOffset.UtcNow;
        var claims = new Dictionary<string, object>
        {
            ["iss"] = "https://savior.local",
            ["sub"] = "dpop",
            ["aud"] = audience,
            ["exp"] = now.AddMinutes(5).ToUnixTimeSeconds(),
            ["jti"] = RandomHex(16),
            ["cnf"] = new Dictionary<string, string> { ["jti"] = RandomHex(16) }
        };

        var headerJson = JsonSerializer.Serialize(header);
        var claimsJson = JsonSerializer.Serialize(claims);
        var headerSegment = Base64Url(Encoding.UTF8.GetBytes(headerJson));
        var claimsSegment = Base64Url(Encoding.UTF8.GetBytes(claimsJson));
        var unsignedInput = headerSegment + "." + claimsSegment;

        byte[] signature;
        try
        {
            signature = ecdsa.SignData(Encoding.UTF8.GetBytes(unsignedInput), System.Security.Cryptography.HashAlgorithmName.SHA256);
        }
        catch (Exception)
        {
            return null;
        }

        return unsignedInput + "." + Base64Url(signature);
    }

    private static string Base64Url(byte[] bytes)
    {
        return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    private static string RandomHex(int count)
    {
        byte[] bytes = new byte[count];
        RandomNumberGenerator.Fill(bytes);
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
