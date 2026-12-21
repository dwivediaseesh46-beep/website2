namespace Savior.Api.Security;

/// <summary>
/// Builds tenant-isolation predicates for queries against the PostgreSQL
/// hrms schema (TenantId column).
/// </summary>
public static class TenantIsolation
{
    public static string BuildTenantPredicate(string tenantId)
    {
        var escaped = tenantId.Replace("'", "''");
        return $"\"TenantId\" = '{escaped}'";
    }
}
