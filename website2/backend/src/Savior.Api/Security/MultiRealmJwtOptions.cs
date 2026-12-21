namespace Savior.Api.Security;

/// <summary>
/// The five Keycloak realm issuer URLs the backend accepts tokens from.
/// Each realm has a public client named exactly like the realm.
/// </summary>
public static class MultiRealmJwtOptions
{
    public static readonly string[] Issuers =
    [
        "http://localhost:8080/realms/hrms",
        "http://localhost:8080/realms/customer",
        "http://localhost:8080/realms/supplier",
        "http://localhost:8080/realms/visitor",
        "http://localhost:8080/realms/recruitment",
    ];

    /// Allowed clock skew (seconds) for exp/nbf validation.
    public const int ClockSkewSeconds = 30;

    /// Maps a realm key to its JWT portal_type claim value.
    public static readonly IReadOnlyDictionary<string, string> PortalTypeByKey =
        new Dictionary<string, string>
        {
            ["hrms"] = "company",
            ["customer"] = "customer",
            ["supplier"] = "supplier",
            ["visitor"] = "visitor",
            ["recruitment"] = "recruitment",
        };
}
