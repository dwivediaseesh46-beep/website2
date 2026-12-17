using System.Text.Json.Serialization;

namespace Savior.Modules.Leadership.Domain;

public sealed class LeadershipMember
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("title")] public string Title { get; set; } = "";
    [JsonPropertyName("category")] public string Category { get; set; } = "";
    [JsonPropertyName("message")] public string Message { get; set; } = "";
    [JsonPropertyName("photoUrl")] public string PhotoUrl { get; set; } = "";
    [JsonPropertyName("videoUrl")] public string VideoUrl { get; set; } = "";
    [JsonPropertyName("sortOrder")] public int SortOrder { get; set; }
    [JsonPropertyName("isActive")] public bool IsActive { get; set; }
    [JsonPropertyName("createdAt")] public string CreatedAt { get; set; } = "";
    [JsonPropertyName("updatedAt")] public string UpdatedAt { get; set; } = "";
}
