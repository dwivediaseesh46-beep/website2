using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Savior.BuildingBlocks.Auditing;
using Savior.BuildingBlocks.Common;
using Savior.BuildingBlocks.Errors;
using Savior.BuildingBlocks.Http;
using Savior.BuildingBlocks.Validation;
using Savior.Modules.Roles.Data;
using Savior.Modules.Roles.Domain;

namespace Savior.Modules.Roles.Services;

public sealed class CreateRoleRequest
{
    public string Code { get; set; } = "";
    public string Label { get; set; } = "";
    public string Description { get; set; } = "";
}

public sealed class PatchRoleRequest
{
    public string? Label { get; set; }
    public string? Description { get; set; }
    public bool? IsActive { get; set; }
}

public sealed class RoleService
{
    private readonly IRoleStore _roles;
    private readonly IAuditWriter _audit;
    private readonly ILogger<RoleService> _logger;

    public RoleService(IRoleStore roles, IAuditWriter audit, ILogger<RoleService> logger)
    {
        _roles = roles;
        _audit = audit;
        _logger = logger;
    }

    public Task<List<DbRole>> ListAsync(string tenantId, CancellationToken cancellationToken = default) =>
        _roles.ListAsync(tenantId, cancellationToken);

    public Task<DbRole?> GetAsync(string id, string tenantId, CancellationToken cancellationToken = default) =>
        _roles.GetByIdAsync(id, tenantId, cancellationToken);

    public async Task<DbRole> CreateAsync(HttpContext ctx, ActorInfo actor, CreateRoleRequest request, CancellationToken cancellationToken = default)
    {
        var code = (request.Code ?? "").Trim().ToLowerInvariant();
        var label = (request.Label ?? "").Trim();
        var description = (request.Description ?? "").Trim();

        if (!InputValidation.ValidRoleCode(code))
            throw AppException.BadRequest("VALIDATION_ERROR", "role code must match ^[a-z][a-z0-9_]{1,30}$");
        if (label.Length == 0 || label.Length > 80)
            throw AppException.BadRequest("VALIDATION_ERROR", "label required (max 80 chars)");
        if (description.Length > 500)
            throw AppException.BadRequest("VALIDATION_ERROR", "description too long (max 500 chars)");

        var tenantId = ctx.GetTenantId();
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);

        DbRole? role;
        try
        {
            var existing = await _roles.FindByCodeAsync(code, tenantId, cancellationToken);
            if (existing is not null)
            {
                var (existingId, existingDeleted) = existing.Value;
                if (!existingDeleted)
                    throw AppException.Conflict("DUPLICATE_ROLE", "a role with this code already exists");

                await _roles.RestoreAsync(existingId, label, description, actor.Id, now, nowText, cancellationToken);
                role = await _roles.GetByIdAsync(existingId, tenantId, cancellationToken);
                await ctx.AuditFromRequestAsync(_audit, new AuditEntry
                {
                    Action = AuditAction.Create,
                    Entity = "roles",
                    EntityId = existingId,
                    NewValue = new Dictionary<string, object?> { ["code"] = code, ["label"] = label, ["description"] = description },
                    Metadata = new Dictionary<string, object?> { ["restored"] = true }
                }, cancellationToken);
                return role!;
            }

            var newId = Guid.NewGuid().ToString();
            await _roles.CreateAsync(newId, code, label, description, tenantId, actor.Id, now, nowText, cancellationToken);
            role = await _roles.GetByIdAsync(newId, tenantId, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Create,
                Entity = "roles",
                EntityId = newId,
                NewValue = new Dictionary<string, object?> { ["code"] = code, ["label"] = label, ["description"] = description }
            }, cancellationToken);
            return role!;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create role");
            throw AppException.Internal("INTERNAL_ERROR", "failed to create role");
        }
    }

    public async Task<DbRole> PatchAsync(HttpContext ctx, ActorInfo actor, string id, PatchRoleRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        var existing = await _roles.GetByIdAsync(id, tenantId, cancellationToken);
        if (existing is null)
            throw AppException.NotFound("ROLE_NOT_FOUND", "role not found");

        var nextLabel = existing.Label;
        var nextDescription = existing.Description;
        var nextActive = existing.IsActive;

        if (request.Label is not null)
        {
            nextLabel = request.Label.Trim();
            if (nextLabel.Length == 0 || nextLabel.Length > 80)
                throw AppException.BadRequest("VALIDATION_ERROR", "label required (max 80 chars)");
        }
        if (request.Description is not null)
        {
            nextDescription = request.Description.Trim();
            if (nextDescription.Length > 500)
                throw AppException.BadRequest("VALIDATION_ERROR", "description too long (max 500 chars)");
        }
        if (request.IsActive is not null) nextActive = request.IsActive.Value;

        DbRole? updated;
        try
        {
            var now = DateTimeOffset.UtcNow;
            await _roles.UpdateAsync(id, nextLabel, nextDescription, nextActive, actor.Id, now, TimeFmt.Rfc3339(now), tenantId, cancellationToken);
            updated = await _roles.GetByIdAsync(id, tenantId, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update role");
            throw AppException.Internal("INTERNAL_ERROR", "failed to update role");
        }

        await ctx.AuditFromRequestAsync(_audit, new AuditEntry
        {
            Action = AuditAction.Update,
            Entity = "roles",
            EntityId = id,
            OldValue = new Dictionary<string, object?>
            {
                ["label"] = existing.Label, ["description"] = existing.Description, ["isActive"] = existing.IsActive
            },
            NewValue = new Dictionary<string, object?>
            {
                ["label"] = nextLabel, ["description"] = nextDescription, ["isActive"] = nextActive
            }
        }, cancellationToken);
        return updated!;
    }

    public async Task DeleteAsync(HttpContext ctx, ActorInfo actor, string id, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        var existing = await _roles.GetByIdAsync(id, tenantId, cancellationToken);
        if (existing is null)
            throw AppException.NotFound("ROLE_NOT_FOUND", "role not found");
        if (existing.IsSystem)
            throw AppException.Conflict("SYSTEM_ROLE", "system roles cannot be deleted");
        if (existing.UserCount > 0)
            throw AppException.Conflict("ROLE_IN_USE", "role has assigned users and cannot be deleted");

        try
        {
            var now = DateTimeOffset.UtcNow;
            await _roles.SoftDeleteAsync(id, actor.Id, now, TimeFmt.Rfc3339(now), tenantId, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to soft delete role");
            throw AppException.Internal("INTERNAL_ERROR", "failed to delete role");
        }

        await ctx.AuditFromRequestAsync(_audit, new AuditEntry
        {
            Action = AuditAction.Delete,
            Entity = "roles",
            EntityId = id,
            OldValue = new Dictionary<string, object?> { ["code"] = existing.Code, ["label"] = existing.Label },
            Metadata = new Dictionary<string, object?> { ["softDelete"] = true }
        }, cancellationToken);
    }
}
