using System.Text;
using Savior.BuildingBlocks.Http;
using Savior.BuildingBlocks.Security;
using Savior.Modules.CustomFields.Domain;
using Savior.Modules.CustomFields.Services;

namespace Savior.Tests;

public sealed class ScryptTests
{
    // Legacy Go vector: Go hashPassword uses scrypt(password, []byte(saltHexString), 16384, 8, 1, 64)
    // where saltHexString is the hex-encoded salt. Salt bytes "0123456789abcdef" hex-encode to
    // LegacySaltHex below; the derived key is computed over the ASCII bytes of that hex string.
    // (Cross-checked against Python hashlib.scrypt with the same inputs.)
    private const string LegacySaltHex = "30313233343536373839616263646566";
    private const string LegacyDerivedKeyHex =
        "211b461c107634158f0445739de180908918684b953af7011f0a434d14ab070f94e" +
        "3574ffda669238a92ae3cb1327cf3d82f3524a1ce7b25f2bced97eae9e811";

    [Fact]
    public void DeriveKey_MatchesLegacyGoVector()
    {
        var dk = ScryptKdf.DeriveKey(
            Encoding.UTF8.GetBytes("Passw0rd!"),
            Encoding.UTF8.GetBytes(LegacySaltHex),
            1 << 14, 8, 1, 64);
        Assert.Equal(LegacyDerivedKeyHex, Convert.ToHexString(dk).ToLowerInvariant());
    }

    [Fact]
    public void VerifyPassword_AcceptsLegacyStoredHash()
    {
        var stored = LegacySaltHex + ":" + LegacyDerivedKeyHex;
        Assert.True(ScryptKdf.VerifyPassword("Passw0rd!", stored));
        Assert.False(ScryptKdf.VerifyPassword("Passw0rd?", stored));
    }

    [Fact]
    public void HashPassword_RoundTripsAndUsesLegacyFormat()
    {
        var stored = ScryptKdf.HashPassword("S3cure!Pass");
        var parts = stored.Split(':');
        Assert.Equal(2, parts.Length);
        Assert.Equal(32, parts[0].Length);
        Assert.Equal(128, parts[1].Length);
        Assert.True(ScryptKdf.VerifyPassword("S3cure!Pass", stored));
        Assert.False(ScryptKdf.VerifyPassword("wrong", stored));
    }

    [Fact]
    public void VerifyPassword_RejectsMalformedHashes()
    {
        Assert.False(ScryptKdf.VerifyPassword("x", "no-colon"));
        Assert.False(ScryptKdf.VerifyPassword("x", "abcd:not-hex!"));
    }
}

public sealed class JwtTests
{
    private static readonly JwtService Service = new("test-secret-at-least-32-chars-long!!");

    [Fact]
    public void IssueThenVerify_RoundTripsClaims()
    {
        var exp = DateTimeOffset.UtcNow.AddHours(24).ToUnixTimeSeconds();
        var token = Service.Issue("user-1", "jdoe", "admin", "tenant_admin", "T1", "jti-123", exp);
        var claims = Service.Verify(token);
        Assert.Equal("user-1", claims.Sub);
        Assert.Equal("jti-123", claims.Jti);
        Assert.Equal("admin", claims.Role);
        Assert.Equal("T1", claims.TenantId);
        Assert.Equal(FapiConstants.Issuer, claims.Iss);
        Assert.Equal(FapiConstants.Audience, claims.Aud);
        Assert.Equal(exp, claims.Exp);
        Assert.True(claims.Iat > 0 && claims.Iat <= DateTimeOffset.UtcNow.ToUnixTimeSeconds());
    }

    [Fact]
    public void Verify_RejectsTokenSignedWithDifferentSecret()
    {
        var exp = DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds();
        var token = Service.Issue("user-1", "jdoe", "admin", "tenant_admin", "T1", "jti-1", exp);
        var other = new JwtService("another-secret-that-is-also-long-enough");
        Assert.Throws<FormatException>(() => other.Verify(token));
    }

    [Fact]
    public void Verify_RejectsExpiredToken()
    {
        var exp = DateTimeOffset.UtcNow.AddMinutes(-5).ToUnixTimeSeconds();
        var token = Service.Issue("user-1", "jdoe", "admin", "tenant_admin", "T1", "jti-2", exp);
        Assert.Throws<FormatException>(() => Service.Verify(token));
    }

    [Fact]
    public void Verify_RejectsMalformedTokens()
    {
        Assert.Throws<FormatException>(() => Service.Verify("not-a-jwt"));
        Assert.Throws<FormatException>(() => Service.Verify("a.b.c"));
        Assert.Throws<FormatException>(() => Service.Verify(""));
    }
}

public sealed class CustomFieldValueValidatorTests
{
    private static CustomFieldDef Def(string key, string type, bool required = false, params string[] options) => new()
    {
        Key = key,
        Label = key,
        Type = type,
        Required = required,
        Options = options.ToList()
    };

    private static List<CustomFieldDef> SampleDefs() =>
    [
        Def("fullName", "text", required: true),
        Def("years", "number"),
        Def("email", "email"),
        Def("shift", "radio", options: ["day", "night"]),
        Def("notes", "multiline")
    ];

    [Fact]
    public void Validate_ValidValues_Pass()
    {
        var values = new Dictionary<string, string>
        {
            ["fullName"] = "Jane Doe",
            ["years"] = "5",
            ["email"] = "jane@example.com",
            ["shift"] = "DAY",
            ["notes"] = "hello"
        };
        Assert.Empty(CustomFieldValueValidator.Validate(SampleDefs(), values));
    }

    [Fact]
    public void Validate_UnknownKey_IsRejected()
    {
        var values = new Dictionary<string, string>
        {
            ["fullName"] = "Jane",
            ["bogus"] = "x"
        };
        var errors = CustomFieldValueValidator.Validate(SampleDefs(), values);
        Assert.Contains(errors, e => e.Contains("unknown"));
    }

    [Fact]
    public void Validate_MissingRequired_IsRejected()
    {
        var errors = CustomFieldValueValidator.Validate(SampleDefs(), new Dictionary<string, string>());
        Assert.Contains(errors, e => e.Contains("required"));
    }

    [Fact]
    public void Validate_InvalidNumberEmailAndOption_AreRejected()
    {
        var values = new Dictionary<string, string>
        {
            ["fullName"] = "Jane",
            ["years"] = "five",
            ["email"] = "not-an-email",
            ["shift"] = "swing"
        };
        var errors = CustomFieldValueValidator.Validate(SampleDefs(), values);
        Assert.Equal(3, errors.Count);
    }

    [Fact]
    public void Validate_OversizedText_IsRejected()
    {
        var values = new Dictionary<string, string>
        {
            ["fullName"] = new string('a', CustomFieldValueValidator.MaxTextLength + 1)
        };
        var errors = CustomFieldValueValidator.Validate(SampleDefs(), values);
        Assert.Contains(errors, e => e.Contains("too long"));
    }

    [Fact]
    public void Validate_OptionalEmptyValues_Pass()
    {
        var values = new Dictionary<string, string>
        {
            ["fullName"] = "Jane",
            ["years"] = "",
            ["email"] = "  "
        };
        Assert.Empty(CustomFieldValueValidator.Validate(SampleDefs(), values));
    }
}
