using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Savior.BuildingBlocks.Auditing;
using Savior.BuildingBlocks.Errors;
using Savior.BuildingBlocks.Http;
using Savior.BuildingBlocks.Tenancy;
using Savior.BuildingBlocks.Validation;
using Savior.Modules.Identity.Data;
using Savior.Modules.Identity.Domain;
using Savior.Modules.Roles.Data;

namespace Savior.Modules.Users.Services;

public sealed class CreateUserRequest
{
    public string Email { get; set; } = "";
    public string Username { get; set; } = "";
    public string FullName { get; set; } = "";
    public string Department { get; set; } = "";
    public string Password { get; set; } = "";
    public string Role { get; set; } = "";
    public string ProfileType { get; set; } = "";
}

public sealed class PatchUserRequest
{
    public string FullName { get; set; } = "";
    public string Department { get; set; } = "";
    public string Role { get; set; } = "";
    public string ProfileType { get; set; } = "";
}

public sealed class AdminUserService
{
    private readonly IUserStore _users;
    private readonly ISessionStore _sessions;
    private readonly IRoleCatalog _roleCatalog;
    private readonly IAuditWriter _audit;
    private readonly ILogger<AdminUserService> _logger;

    public AdminUserService(IUserStore users, ISessionStore sessions, IRoleCatalog roleCatalog, IAuditWriter audit, ILogger<AdminUserService> logger)
    {
        _users = users;
        _sessions = sessions;
        _roleCatalog = roleCatalog;
        _audit = audit;
        _logger = logger;
    }

    public Task<List<AppUser>> ListAsync(string tenantId, CancellationToken cancellationToken = default) =>
        _users.ListByTenantAsync(tenantId, cancellationToken);

    public async Task<AppUser> CreateAsync(HttpContext ctx, ActorInfo actor, CreateUserRequest request, CancellationToken cancellationToken = default)
    {
        var email = InputValidation.SanitizeIdentifier(request.Email);
        var fullName = (request.FullName ?? "").Trim();
        var department = (request.Department ?? "").Trim();
        var username = (request.Username ?? "").Trim();

        if (!InputValidation.IsValidEmail(email))
            throw AppException.BadRequest("VALIDATION_ERROR", "valid email required");
        if (fullName.Length == 0 || fullName.Length > 120)
            throw AppException.BadRequest("VALIDATION_ERROR", "full name required (max 120 chars)");
        if (department.Length > 120)
            throw AppException.BadRequest("VALIDATION_ERROR", "department too long");
        var (passwordOk, passwordError) = InputValidation.IsValidPassword(request.Password ?? "");
        if (!passwordOk)
            throw AppException.BadRequest("VALIDATION_ERROR", passwordError);

        var role = string.IsNullOrEmpty(request.Role) ? AppRole.Viewer : request.Role;
        var tenantId = ctx.GetTenantId();
        if (!await _roleCatalog.IsUsableAsync(role, tenantId, cancellationToken))
            throw AppException.BadRequest("INVALID_ROLE", "role is not defined or inactive for this tenant");

        var existing = await _users.FindByIdentifierAsync(email, cancellationToken);
        if (existing is not null)
            throw AppException.Conflict("DUPLICATE_ACCOUNT", "this email is already registered");

        if (department.Length == 0) department = "Embedded R&D (Okhla HQ)";

        AppUser user;
        try
        {
            user = await _users.CreateUserAsync(email, fullName, department, username, request.Password,
                role, request.ProfileType ?? "", tenantId, actor.Id, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create user");
            throw AppException.Internal("INTERNAL_ERROR", "failed to create user");
        }

        await ctx.AuditFromRequestAsync(_audit, new AuditEntry
        {
            Action = AuditAction.Create,
            Entity = "users",
            EntityId = user.Id,
            NewValue = new Dictionary<string, object?>
            {
                ["email"] = user.Email, ["role"] = user.Role, ["profileType"] = user.ProfileType
            },
            Metadata = new Dictionary<string, object?> { ["via"] = "settings/users POST" }
        }, cancellationToken);
        return user;
    }

    public async Task<AppUser> PatchAsync(HttpContext ctx, ActorInfo actor, string id, PatchUserRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        AppUser? target;
        try { target = await _users.FindByIdAsync(id, cancellationToken); }
        catch { target = null; }
        if (target is null || TenantContext.TenantOrDefault(target.TenantId) != tenantId)
            throw AppException.NotFound("USER_NOT_FOUND", "user not found");

        if (!string.IsNullOrEmpty(request.Role) &&
            !await _roleCatalog.IsUsableAsync(request.Role, tenantId, cancellationToken))
            throw AppException.BadRequest("INVALID_ROLE", "role is not defined or inactive for this tenant");

        AppUser? updated;
        try
        {
            updated = await _users.UpdateUserRoleAndProfileAsync(id, request.FullName ?? "", request.Department ?? "",
                request.Role ?? "", request.ProfileType ?? "", actor.Id, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update user {UserId}", id);
            throw AppException.Internal("INTERNAL_ERROR", "failed to update user");
        }
        if (updated is null)
            throw AppException.NotFound("USER_NOT_FOUND", "user not found");

        await ctx.AuditFromRequestAsync(_audit, new AuditEntry
        {
            Action = AuditAction.Update,
            Entity = "users",
            EntityId = id,
            OldValue = new Dictionary<string, object?>
            {
                ["fullName"] = target.FullName, ["department"] = target.Department,
                ["role"] = target.Role, ["profileType"] = target.ProfileType
            },
            NewValue = new Dictionary<string, object?>
            {
                ["fullName"] = updated.FullName, ["department"] = updated.Department,
                ["role"] = updated.Role, ["profileType"] = updated.ProfileType
            },
            Metadata = new Dictionary<string, object?> { ["via"] = "settings/users PATCH" }
        }, cancellationToken);

        _logger.LogInformation("User role/profile updated {UserId}", id);
        return updated;
    }

    public async Task DeleteAsync(HttpContext ctx, ActorInfo actor, string id, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        var tenantAdminCount = 0;
        try { tenantAdminCount = await _users.CountTenantAdminsAsync(cancellationToken); }
        catch { /* legacy ignores count errors */ }

        AppUser? target;
        try { target = await _users.FindByIdAsync(id, cancellationToken); }
        catch { target = null; }
        if (target is null || TenantContext.TenantOrDefault(target.TenantId) != tenantId)
            throw AppException.NotFound("USER_NOT_FOUND", "user not found");

        if (target.Role == AppRole.TenantAdmin && tenantAdminCount <= 1)
            throw AppException.Conflict("LAST_TENANT_ADMIN", "cannot delete the only remaining TenantAdmin");

        try
        {
            await _users.SoftDeleteUserAsync(id, actor.Id, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to soft delete user");
            throw AppException.Internal("INTERNAL_ERROR", "failed to delete user");
        }
        await _sessions.DeleteAllForUserAsync(id, cancellationToken);

        await ctx.AuditFromRequestAsync(_audit, new AuditEntry
        {
            Action = AuditAction.Delete,
            Entity = "users",
            EntityId = id,
            OldValue = new Dictionary<string, object?>
            {
                ["email"] = target.Email, ["fullName"] = target.FullName,
                ["role"] = target.Role, ["profileType"] = target.ProfileType
            },
            Metadata = new Dictionary<string, object?>
            {
                ["softDelete"] = true, ["deletedRole"] = target.Role, ["deletedEmail"] = target.Email
            }
        }, cancellationToken);

        _logger.LogInformation("User soft deleted {UserId}", id);
    }
}
