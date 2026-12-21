using System.Text.Json;

namespace Savior.Api.Security;

/// <summary>
/// The validated identity extracted from a Keycloak JWT, after
/// multi-realm issuer/lifetime validation and DPoP proof checks.
/// </summary>
public sealed record ValidatedJwt
{
    public required string AccessToken { get; init; }
    /// Portal key, e.g. "hrms".
    public required string Portal { get; init; }
    /// JWT portal_type claim, e.g. "company".
    public required string PortalType { get; init; }
    /// JWT client_roles claim (client roles for the portal).
    public IReadOnlyList<string> ClientRoles { get; init; } = [];
    /// TenantId extracted from the organizations claim (hrms realm only).
    public string? TenantId { get; init; }
    /// Group paths from the groups claim.
    public IReadOnlyList<string> GroupPaths { get; init; } = [];

    public bool HasAnyRole(params string[] roles) =>
        ClientRoles.Contains(roles.FirstOrDefault()) || roles.Any(r => ClientRoles.Contains(r));
}

/// <summary>
/// Helpers to extract the spec claims from a JWT payload
/// (<see cref="JsonElement"/>).
/// </summary>
public static class JwtPayloadReader
{
    public static string? GetString(JsonElement payload, string name)
    {
        if (!payload.TryGetProperty(name, out var el) || el.ValueKind != JsonValueKind.String)
            return null;
        return el.GetString();
    }

    public static IReadOnlyList<string> GetStringArray(JsonElement payload, string name)
    {
        if (!payload.TryGetProperty(name, out var el) || el.ValueKind != JsonValueKind.Array)
            return [];
        var result = new List<string>();
        foreach (var item in el.EnumerateArray())
        {
            if (item.ValueKind == JsonValueKind.String)
                result.Add(item.GetString() ?? string.Empty);
        }
        return result;
    }

    /// Extracts the TenantId from the organizations claim (string, object
    /// with TenantId, or array of those).
    public static string? ExtractTenantId(JsonElement payload)
    {
        if (!payload.TryGetProperty("organizations", out var el) || el.ValueKind == JsonValueKind.Null)
            return null;

        if (el.ValueKind == JsonValueKind.String)
            return el.GetString();

        if (el.ValueKind == JsonValueKind.Object)
        {
            if (el.TryGetProperty("TenantId", out var t) && t.ValueKind == JsonValueKind.String)
                return t.GetString();
            return null;
        }

        if (el.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in el.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String && !string.IsNullOrEmpty(item.GetString()))
                    return item.GetString();
                if (item.ValueKind == JsonValueKind.Object && item.TryGetProperty("TenantId", out var t) && t.ValueKind == JsonValueKind.String)
                    return t.GetString();
            }
        }
        return null;
    }

    /// Extracts group paths from the groups claim (array of strings, or
    /// objects with a path/id property).
    public static IReadOnlyList<string> ExtractGroupPaths(JsonElement payload)
    {
        if (!payload.TryGetProperty("groups", out var el) || el.ValueKind != JsonValueKind.Array)
            return [];
        var result = new List<string>();
        foreach (var item in el.EnumerateArray())
        {
            if (item.ValueKind == JsonValueKind.String && !string.IsNullOrEmpty(item.GetString()))
            {
                result.Add(item.GetString()!);
            }
            else if (item.ValueKind == JsonValueKind.Object)
            {
                foreach (var prop in item.EnumerateObject())
                {
                    if ((prop.Name == "path" || prop.Name == "id") && prop.Value.ValueKind == JsonValueKind.String && !string.IsNullOrEmpty(prop.Value.GetString()))
                    {
                        result.Add(prop.Value.GetString()!);
                        break;
                    }
                }
            }
        }
        return result;
    }
}
