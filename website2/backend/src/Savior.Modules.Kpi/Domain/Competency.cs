using System.Text.Json.Serialization;

namespace Savior.Modules.Kpi.Domain;

public sealed class Competency
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("framework_id")]
    public string FrameworkId { get; set; } = "";

    [JsonPropertyName("parent_id")]
    public string? ParentId { get; set; }

    [JsonPropertyName("code")]
    public string Code { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("description")]
    public string Description { get; set; } = "";

    [JsonPropertyName("category")]
    public string Category { get; set; } = "";

    [JsonPropertyName("weight")]
    public decimal Weight { get; set; }

    [JsonPropertyName("level")]
    public int Level { get; set; }

    [JsonPropertyName("sort_order")]
    public int SortOrder { get; set; }

    [JsonPropertyName("is_active")]
    public bool IsActive { get; set; } = true;

    [JsonPropertyName("tenant_id")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("created_id")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("created_date")]
    public string CreatedDate { get; set; } = "";
}