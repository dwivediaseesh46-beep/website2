using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Savior.BuildingBlocks.Http;

namespace Savior.BuildingBlocks.Security;

public sealed class JwtClaims
{
    [JsonPropertyName("sub")] public string Sub { get; set; } = "";
    [JsonPropertyName("jti")] public string Jti { get; set; } = "";
    [JsonPropertyName("iss")] public string Iss { get; set; } = "";
    [JsonPropertyName("aud")] public string Aud { get; set; } = "";
    [JsonPropertyName("role")] public string Role { get; set; } = "";
    [JsonPropertyName("profileType")] public string ProfileType { get; set; } = "";
    [JsonPropertyName("username")] public string Username { get; set; } = "";
    [JsonPropertyName("tenantId")] public string TenantId { get; set; } = "";
    [JsonPropertyName("iat")] public long Iat { get; set; }
    [JsonPropertyName("exp")] public long Exp { get; set; }
}

public interface IJwtService
{
    string Issue(string userId, string username, string role, string profileType, string tenantId, string jti, long expiresAtUnix);
    JwtClaims Verify(string token);
}

public sealed class JwtService : IJwtService
{
    private readonly byte[] _secret;

    public JwtService(string secret) => _secret = Encoding.UTF8.GetBytes(secret);

    public string Issue(string userId, string username, string role, string profileType, string tenantId, string jti, long expiresAtUnix)
    {
        var header = "{\"alg\":\"HS256\",\"typ\":\"JWT\"}";
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var payload = JsonSerializer.Serialize(new JwtClaims
        {
            Sub = userId,
            Jti = jti,
            Iss = FapiConstants.Issuer,
            Aud = FapiConstants.Audience,
            Role = role,
            ProfileType = profileType,
            Username = username,
            TenantId = tenantId,
            Iat = now,
            Exp = expiresAtUnix
        });
        var signingInput = Base64UrlEncode(Encoding.UTF8.GetBytes(header)) + "." + Base64UrlEncode(Encoding.UTF8.GetBytes(payload));
        using var hmac = new HMACSHA256(_secret);
        var sig = hmac.ComputeHash(Encoding.UTF8.GetBytes(signingInput));
        return signingInput + "." + Base64UrlEncode(sig);
    }

    public JwtClaims Verify(string token)
    {
        var parts = token.Split('.');
        if (parts.Length != 3) throw new FormatException("invalid token");
        using var hmac = new HMACSHA256(_secret);
        var expectedSig = hmac.ComputeHash(Encoding.UTF8.GetBytes(parts[0] + "." + parts[1]));
        byte[] providedSig;
        try { providedSig = Base64UrlDecode(parts[2]); }
        catch { throw new FormatException("invalid signature"); }
        if (providedSig.Length != expectedSig.Length || !CryptographicOperations.FixedTimeEquals(expectedSig, providedSig))
            throw new FormatException("invalid signature");

        byte[] payloadBytes;
        try { payloadBytes = Base64UrlDecode(parts[1]); }
        catch { throw new FormatException("invalid payload"); }
        JwtClaims claims;
        try { claims = JsonSerializer.Deserialize<JwtClaims>(payloadBytes) ?? throw new FormatException("invalid payload"); }
        catch (JsonException) { throw new FormatException("invalid payload"); }

        if (claims.Exp <= DateTimeOffset.UtcNow.ToUnixTimeSeconds()) throw new FormatException("token expired");
        if (claims.Iss != FapiConstants.Issuer || claims.Aud != FapiConstants.Audience)
            throw new FormatException("invalid issuer/audience");
        return claims;
    }

    private static string Base64UrlEncode(byte[] data) =>
        Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[] Base64UrlDecode(string value)
    {
        var s = value.Replace('-', '+').Replace('_', '/');
        switch (s.Length % 4)
        {
            case 2: s += "=="; break;
            case 3: s += "="; break;
        }
        return Convert.FromBase64String(s);
    }
}
