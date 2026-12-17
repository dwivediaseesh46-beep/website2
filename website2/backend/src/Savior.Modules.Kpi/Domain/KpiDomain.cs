using System.Text.Json.Serialization;

namespace Savior.Modules.Kpi.Domain;

public sealed class KpiMetric
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("code")]
    public string Code { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("description")]
    public string Description { get; set; } = "";

    [JsonPropertyName("formula")]
    public string Formula { get; set; } = "";

    [JsonPropertyName("targetType")]
    public string TargetType { get; set; } = "";

    [JsonPropertyName("unit")]
    public string Unit { get; set; } = "";

    [JsonPropertyName("isActive")]
    public bool IsActive { get; set; } = true;

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("updatedId")]
    public string UpdatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";

    [JsonPropertyName("updatedDate")]
    public string UpdatedDate { get; set; } = "";

    [JsonPropertyName("createdAt")]
    public string CreatedAt { get; set; } = "";

    [JsonPropertyName("updatedAt")]
    public string UpdatedAt { get; set; } = "";

    [JsonPropertyName("deletedAt")]
    public string? DeletedAt { get; set; }
}

public sealed class KpiTarget
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("metricId")]
    public string MetricId { get; set; } = "";

    [JsonPropertyName("period")]
    public string Period { get; set; } = "";

    [JsonPropertyName("targetValue")]
    public decimal TargetValue { get; set; }

    [JsonPropertyName("actualValue")]
    public decimal ActualValue { get; set; }

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";
}

public sealed class KpiResult
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("metricId")]
    public string MetricId { get; set; } = "";

    [JsonPropertyName("period")]
    public string Period { get; set; } = "";

    [JsonPropertyName("achievedValue")]
    public decimal AchievedValue { get; set; }

    [JsonPropertyName("targetValue")]
    public decimal TargetValue { get; set; }

    [JsonPropertyName("achievementPercent")]
    public decimal AchievementPercent { get; set; }

    [JsonPropertyName("status")]
    public string Status { get; set; } = "";

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";
}

public static class KpiValues
{
    public static readonly string[] KpiStatuses = ["on_track", "at_risk", "off_track", "achieved", "not_started"];
}
