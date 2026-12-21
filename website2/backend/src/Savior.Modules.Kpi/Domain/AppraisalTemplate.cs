using System.Text.Json.Serialization;

namespace Savior.Modules.Kpi.Domain;

public sealed class AppraisalTemplate
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("code")]
    public string Code { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("description")]
    public string Description { get; set; } = "";

    [JsonPropertyName("template_type")]
    public string TemplateType { get; set; } = "";

    [JsonPropertyName("framework_id")]
    public string? FrameworkId { get; set; }

    [JsonPropertyName("scale_id")]
    public string? ScaleId { get; set; }

    [JsonPropertyName("sections")]
    public string SectionsJson { get; set; } = "";

    [JsonPropertyName("is_default")]
    public bool IsDefault { get; set; }

    [JsonPropertyName("is_active")]
    public bool IsActive { get; set; } = true;

    [JsonPropertyName("tenant_id")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("created_id")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("updated_id")]
    public string UpdatedId { get; set; } = "";

    [JsonPropertyName("created_date")]
    public string CreatedDate { get; set; } = "";

    [JsonPropertyName("updated_date")]
    public string UpdatedDate { get; set; } = "";

    [JsonPropertyName("created_at")]
    public string CreatedAt { get; set; } = "";

    [JsonPropertyName("updated_at")]
    public string UpdatedAt { get; set; } = "";

    [JsonPropertyName("deleted_at")]
    public string? DeletedAt { get; set; }
}