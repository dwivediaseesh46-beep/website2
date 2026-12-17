namespace Savior.BuildingBlocks.Auditing;

public static class AuditAction
{
    public const string Read = "read";
    public const string Create = "create";
    public const string Update = "update";
    public const string Delete = "delete";
    public const string Approve = "approve";
    public const string Reject = "reject";
    public const string Login = "login";
    public const string Logout = "logout";
    public const string BootstrapAdmin = "bootstrap_admin";
    public const string Download = "download";
    public const string Upload = "upload";
}

public sealed class AuditEntry
{
    public string Action { get; set; } = AuditAction.Read;
    public string Entity { get; set; } = "";
    public string? EntityId { get; set; }
    public string? ActorId { get; set; }
    public string? ActorRole { get; set; }
    public string? Ip { get; set; }
    public string? TenantId { get; set; }
    public string? Browser { get; set; }
    public string? Host { get; set; }
    public object? OldValue { get; set; }
    public object? NewValue { get; set; }
    public Dictionary<string, object?>? Metadata { get; set; }
}

public interface IAuditWriter
{
    Task WriteAsync(AuditEntry entry, CancellationToken cancellationToken = default);
}

public sealed record ActorInfo(
    string Id,
    string Username,
    string Role,
    string ProfileType,
    string TenantId,
    string Email = "");
