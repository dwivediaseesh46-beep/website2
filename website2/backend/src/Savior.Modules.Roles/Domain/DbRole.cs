using System.Text.Json.Serialization;

namespace Savior.Modules.Roles.Domain;

public sealed class DbRole
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("code")] public string Code { get; set; } = "";
    [JsonPropertyName("label")] public string Label { get; set; } = "";
    [JsonPropertyName("description")] public string Description { get; set; } = "";
    [JsonPropertyName("isSystem")] public bool IsSystem { get; set; }
    [JsonPropertyName("isActive")] public bool IsActive { get; set; }
    [JsonPropertyName("userCount")] public int UserCount { get; set; }
    [JsonPropertyName("tenantId")] public string TenantId { get; set; } = "";
    [JsonPropertyName("createdId")] public string CreatedId { get; set; } = "";
    [JsonPropertyName("updatedId")] public string UpdatedId { get; set; } = "";
    [JsonPropertyName("createdDate")] public string CreatedDate { get; set; } = "";
    [JsonPropertyName("updatedDate")] public string UpdatedDate { get; set; } = "";
    [JsonPropertyName("createdAt")] public string CreatedAt { get; set; } = "";
    [JsonPropertyName("updatedAt")] public string UpdatedAt { get; set; } = "";
}
