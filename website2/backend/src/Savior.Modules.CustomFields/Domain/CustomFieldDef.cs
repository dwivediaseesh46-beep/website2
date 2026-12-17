using System.Text.Json.Serialization;

namespace Savior.Modules.CustomFields.Domain;

public sealed class CustomFieldDef
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("label")]
    public string Label { get; set; } = "";

    [JsonPropertyName("key")]
    public string Key { get; set; } = "";

    [JsonPropertyName("type")]
    public string Type { get; set; } = "text";

    [JsonPropertyName("required")]
    public bool Required { get; set; }

    [JsonPropertyName("options")]
    public List<string> Options { get; set; } = new();

    [JsonPropertyName("placeholder")]
    public string Placeholder { get; set; } = "";

    [JsonPropertyName("sortOrder")]
    public int SortOrder { get; set; } = 10;

    [JsonPropertyName("isActive")]
    public bool IsActive { get; set; } = true;

    [JsonPropertyName("target")]
    public string Target { get; set; } = "";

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

public sealed class CustomFieldValue
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("fieldKey")]
    public string FieldKey { get; set; } = "";

    [JsonPropertyName("entityType")]
    public string EntityType { get; set; } = "";

    [JsonPropertyName("entityId")]
    public string EntityId { get; set; } = "";

    [JsonPropertyName("value")]
    public string Value { get; set; } = "";

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";
}
