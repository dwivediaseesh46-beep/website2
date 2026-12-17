using System.Text.Json.Serialization;

namespace Savior.Modules.Identity.Domain;

public static class AppRole
{
    public const string TenantAdmin = "tenantadmin";
    public const string Admin = "admin";
    public const string Approver = "approver";
    public const string Customer = "customer";
    public const string Vendor = "vendor";
    public const string Viewer = "viewer";
    public const string Visitor = "visitor";
}

public static class UserProfileType
{
    public const string Staff = "staff";
    public const string Recruitment = "recruitment";
    public const string Visitor = "visitor";
}

public class AppUser
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("username")] public string Username { get; set; } = "";
    [JsonPropertyName("email")] public string Email { get; set; } = "";
    [JsonPropertyName("fullName")] public string FullName { get; set; } = "";
    [JsonPropertyName("department")] public string Department { get; set; } = "";
    [JsonPropertyName("role")] public string Role { get; set; } = "";
    [JsonPropertyName("profileType")] public string ProfileType { get; set; } = "";
    [JsonPropertyName("tenantId")] public string TenantId { get; set; } = "";
    [JsonPropertyName("createdId")] public string CreatedId { get; set; } = "";
    [JsonPropertyName("updatedId")] public string UpdatedId { get; set; } = "";
    [JsonPropertyName("createdDate")] public string CreatedDate { get; set; } = "";
    [JsonPropertyName("updatedDate")] public string UpdatedDate { get; set; } = "";
    [JsonPropertyName("createdAt")] public string CreatedAt { get; set; } = "";

    public AppUser Clone() => (AppUser)MemberwiseClone();
}

public sealed class UserWithHash : AppUser
{
    [JsonIgnore]
    public string PasswordHash { get; set; } = "";

    public AppUser ToAppUser() => new()
    {
        Id = Id, Username = Username, Email = Email, FullName = FullName, Department = Department,
        Role = Role, ProfileType = ProfileType, TenantId = TenantId, CreatedId = CreatedId,
        UpdatedId = UpdatedId, CreatedDate = CreatedDate, UpdatedDate = UpdatedDate, CreatedAt = CreatedAt
    };
}
