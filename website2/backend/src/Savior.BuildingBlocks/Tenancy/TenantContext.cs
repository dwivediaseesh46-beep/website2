using Savior.BuildingBlocks.Auditing;

namespace Savior.BuildingBlocks.Tenancy;

public static class TenantContext
{
    public const string DefaultTenantId = "T20261215000001";

    public static string TenantOrDefault(string? tenantId)
    {
        var trimmed = (tenantId ?? "").Trim();
        return trimmed.Length == 0 ? DefaultTenantId : trimmed;
    }
}
