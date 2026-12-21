using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Savior.BuildingBlocks.Auditing;
using Savior.BuildingBlocks.Errors;
using Savior.BuildingBlocks.Http;
using Savior.Modules.Visitors.Data;
using Savior.Modules.Visitors.Domain;

namespace Savior.Modules.Visitors.Services;

public sealed class VisitorPassService
{
    private readonly IVisitorPassStore _store;
    private readonly IPiiEncryptionService _piiService;
    private readonly IAuditWriter _audit;
    private readonly ILogger<VisitorPassService> _logger;

    public VisitorPassService(
        IVisitorPassStore store,
        IPiiEncryptionService piiService,
        IAuditWriter audit,
        ILogger<VisitorPassService> logger)
    {
        _store = store;
        _piiService = piiService;
        _audit = audit;
        _logger = logger;
    }

    public async Task<List<VisitorPassItem>> ListAsync(string tenantId, CancellationToken cancellationToken = default) =>
        await _store.ListByTenantAsync(tenantId, cancellationToken: cancellationToken);

    public async Task<VisitorPassItem?> GetAsync(string id, string tenantId, CancellationToken cancellationToken = default) =>
        await _store.GetByIdAsync(id, tenantId, cancellationToken);

    public async Task<VisitorPassItem> CreateAsync(HttpContext ctx, string actorId, VisitorPassRequest request, CancellationToken cancellationToken = default)
    {
        var email = (request.Email ?? "").Trim().ToLowerInvariant();
        var fullName = (request.FullName ?? "").Trim();
        var phone = (request.Phone ?? "").Trim();
        var idNumber = (request.IdNumber ?? "").Trim();

        if (fullName.Length == 0 || fullName.Length > 80)
            throw AppException.BadRequest("VALIDATION_ERROR", "full name required (max 80 chars)");
        if (email.Length > 0 && !System.Text.RegularExpressions.Regex.IsMatch(email, @"^[^\s@]+@[^\s@]+\.[^\s@]{2,}$"))
            throw AppException.BadRequest("VALIDATION_ERROR", "invalid email address");
        if (!System.Text.RegularExpressions.Regex.IsMatch(phone, @"^[6-9][0-9]{9}$"))
            throw AppException.BadRequest("VALIDATION_ERROR", "valid 10-digit mobile number required");
        if (!System.Text.RegularExpressions.Regex.IsMatch(idNumber, @"^[A-Z0-9]{6,15}$"))
            throw AppException.BadRequest("VALIDATION_ERROR", "valid ID number required");
        if (string.IsNullOrWhiteSpace(request.DepartmentToVisit))
            throw AppException.BadRequest("VALIDATION_ERROR", "department to visit is required");

        try
        {
            var created = await _store.CreateAsync(request, actorId, cancellationToken);

            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Create,
                Entity = "visitor_passes",
                EntityId = created.Id,
                ActorId = actorId,
                ActorRole = "visitor",
                Metadata = new Dictionary<string, object?> { ["fullName"] = created.FullName, ["email"] = created.Email }
            }, cancellationToken);

            return created;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create visitor pass");
            throw AppException.Internal("INTERNAL_ERROR", "failed to create visitor pass");
        }
    }

    public async Task<VisitorPassItem> UpdateAsync(string id, VisitorPassRequest request, string actorId, CancellationToken cancellationToken = default)
    {
        try
        {
            var updated = await _store.UpdateAsync(id, request, actorId, cancellationToken);
            return updated;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update visitor pass {PassId}", id);
            throw AppException.Internal("INTERNAL_ERROR", "failed to update visitor pass");
        }
    }

    public async Task<VisitorPassItem> ConfirmAsync(HttpContext ctx, string actorId, string passId, VisitorPassRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var updated = await _store.ConfirmAsync(passId, request, actorId, cancellationToken);

            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Update,
                Entity = "visitor_passes",
                EntityId = passId,
                ActorId = actorId,
                Metadata = new Dictionary<string, object?> { ["status"] = "confirmed", ["photoUploaded"] = true }
            }, cancellationToken);

            return updated;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to confirm visitor pass {PassId}", passId);
            throw AppException.Internal("INTERNAL_ERROR", "failed to confirm visitor pass");
        }
    }

    public async Task<VisitorPassItem> ApproveAsync(HttpContext ctx, string actorId, string passId, CancellationToken cancellationToken = default)
    {
        try
        {
            var updated = await _store.ApproveAsync(passId, actorId, cancellationToken);

            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Approve,
                Entity = "visitor_passes",
                EntityId = passId,
                ActorId = actorId,
                Metadata = new Dictionary<string, object?> { ["status"] = "approved_awaiting_submission" }
            }, cancellationToken);

            return updated;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to approve visitor pass {PassId}", passId);
            throw AppException.Internal("INTERNAL_ERROR", "failed to approve visitor pass");
        }
    }

    public async Task RejectAsync(HttpContext ctx, string actorId, string passId, CancellationToken cancellationToken = default)
    {
        try
        {
            await _store.RejectAsync(passId, actorId, cancellationToken);

            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Reject,
                Entity = "visitor_passes",
                EntityId = passId,
                ActorId = actorId,
                Metadata = new Dictionary<string, object?> { ["status"] = "rejected" }
            }, cancellationToken);
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to reject visitor pass {PassId}", passId);
            throw AppException.Internal("INTERNAL_ERROR", "failed to reject visitor pass");
        }
    }

    public async Task SoftDeleteAsync(HttpContext ctx, string actorId, string id, string tenantId, CancellationToken cancellationToken = default)
    {
        try
        {
            await _store.SoftDeleteAsync(id, tenantId, actorId, cancellationToken);

            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Delete,
                Entity = "visitor_passes",
                EntityId = id,
                ActorId = actorId,
                Metadata = new Dictionary<string, object?> { ["softDelete"] = true }
            }, cancellationToken);
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to soft delete visitor pass {PassId}", id);
            throw AppException.Internal("INTERNAL_ERROR", "failed to delete visitor pass");
        }
    }

    public string EncryptField(string plaintext, string keyName = "visitor-pii") => _piiService.Encrypt(plaintext, keyName);
    public string DecryptField(string ciphertext, string keyName = "visitor-pii") => _piiService.Decrypt(ciphertext, keyName);
}
