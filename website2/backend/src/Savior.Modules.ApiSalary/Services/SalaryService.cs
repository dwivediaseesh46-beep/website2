using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Savior.BuildingBlocks.Auditing;
using Savior.BuildingBlocks.Errors;
using Savior.BuildingBlocks.Http;
using Savior.Modules.ApiSalary.Data;
using Savior.Modules.ApiSalary.Domain;

namespace Savior.Modules.ApiSalary.Services;

public sealed class CreateSalaryStructureRequest
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public decimal BasicSalary { get; set; }
    public string Currency { get; set; } = "INR";
    public bool IsActive { get; set; } = true;
}

public sealed class UpdateSalaryStructureRequest
{
    public string? Code { get; set; }
    public string? Name { get; set; }
    public string? Description { get; set; }
    public decimal? BasicSalary { get; set; }
    public string? Currency { get; set; }
    public bool? IsActive { get; set; }
}

public sealed class CreateSalaryComponentRequest
{
    public string StructureId { get; set; } = "";
    public string ComponentType { get; set; } = "earning";
    public string ComponentName { get; set; } = "";
    public string AmountType { get; set; } = "fixed";
    public decimal Value { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class UpdateSalaryComponentRequest
{
    public string ComponentType { get; set; } = "earning";
    public string ComponentName { get; set; } = "";
    public string AmountType { get; set; } = "fixed";
    public decimal Value { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class CreatePayrollRunRequest
{
    public string Period { get; set; } = "";
    public string Status { get; set; } = "draft";
    public decimal TotalGross { get; set; }
    public decimal TotalDeductions { get; set; }
    public decimal TotalNet { get; set; }
    public int EmployeeCount { get; set; }
}

public sealed class SalaryService
{
    private readonly ISalaryStore _store;
    private readonly IAuditWriter _audit;
    private readonly ILogger<SalaryService> _logger;

    public SalaryService(ISalaryStore store, IAuditWriter audit, ILogger<SalaryService> logger)
    {
        _store = store;
        _audit = audit;
        _logger = logger;
    }

    public Task<List<SalaryStructure>> ListStructuresAsync(string tenantId, bool includeInactive = false, CancellationToken cancellationToken = default) =>
        _store.ListStructuresAsync(tenantId, includeInactive, cancellationToken);

    public Task<SalaryStructure?> GetStructureAsync(string id, string tenantId, CancellationToken cancellationToken = default) =>
        _store.GetStructureAsync(id, tenantId, cancellationToken);

    public async Task<SalaryStructure> CreateStructureAsync(HttpContext ctx, ActorInfo actor, CreateSalaryStructureRequest request, CancellationToken cancellationToken = default)
    {
        var code = (request.Code ?? "").Trim().ToLowerInvariant();
        var name = (request.Name ?? "").Trim();
        var description = (request.Description ?? "").Trim();
        var currency = (request.Currency ?? "INR").Trim().ToUpperInvariant();

        if (code.Length == 0 || code.Length > 60)
            throw AppException.BadRequest("VALIDATION_ERROR", "code required (max 60 chars)");
        if (!System.Text.RegularExpressions.Regex.IsMatch(code, @"^[a-z][a-z0-9_]*$"))
            throw AppException.BadRequest("VALIDATION_ERROR", "code must start with a letter; lowercase letters, digits, underscore");
        if (name.Length == 0 || name.Length > 100)
            throw AppException.BadRequest("VALIDATION_ERROR", "name required (max 100 chars)");
        if (description.Length > 500)
            throw AppException.BadRequest("VALIDATION_ERROR", "description too long (max 500 chars)");
        if (request.BasicSalary < 0)
            throw AppException.BadRequest("VALIDATION_ERROR", "basic salary cannot be negative");

        var tenantId = ctx.GetTenantId();
        var existing = (await _store.ListStructuresAsync(tenantId, true, cancellationToken))
            .FirstOrDefault(s => s.Code.Equals(code, StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
            throw AppException.Conflict("DUPLICATE_SALARY_STRUCTURE", "a salary structure with this code already exists");

        var structure = new SalaryStructure
        {
            Code = code,
            Name = name,
            Description = description,
            BasicSalary = request.BasicSalary,
            Currency = currency,
            IsActive = request.IsActive,
            TenantId = tenantId
        };

        try
        {
            var created = await _store.CreateStructureAsync(structure, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Create,
                Entity = "salary_structures",
                EntityId = created.Id,
                NewValue = new Dictionary<string, object?>
                {
                    ["code"] = created.Code, ["name"] = created.Name, ["basicSalary"] = created.BasicSalary,
                    ["currency"] = created.Currency, ["isActive"] = created.IsActive
                }
            }, cancellationToken);
            return created;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create salary structure");
            throw AppException.Internal("INTERNAL_ERROR", "failed to create salary structure");
        }
    }

    public async Task<SalaryStructure> UpdateStructureAsync(HttpContext ctx, ActorInfo actor, string id, UpdateSalaryStructureRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        var existing = await _store.GetStructureAsync(id, tenantId, cancellationToken);
        if (existing is null)
            throw AppException.NotFound("SALARY_NOT_FOUND", "salary structure not found");

        if (request.Code is not null)
        {
            var code = request.Code.Trim().ToLowerInvariant();
            if (!System.Text.RegularExpressions.Regex.IsMatch(code, @"^[a-z][a-z0-9_]*$"))
                throw AppException.BadRequest("VALIDATION_ERROR", "code must start with a letter; lowercase letters, digits, underscore");
            existing.Code = code;
        }
        if (request.Name is not null)
        {
            var name = request.Name.Trim();
            if (name.Length == 0 || name.Length > 100)
                throw AppException.BadRequest("VALIDATION_ERROR", "name required (max 100 chars)");
            existing.Name = name;
        }
        if (request.Description is not null)
        {
            if (request.Description.Length > 500)
                throw AppException.BadRequest("VALIDATION_ERROR", "description too long (max 500 chars)");
            existing.Description = request.Description.Trim();
        }
        if (request.BasicSalary is not null)
        {
            if (request.BasicSalary.Value < 0)
                throw AppException.BadRequest("VALIDATION_ERROR", "basic salary cannot be negative");
            existing.BasicSalary = request.BasicSalary.Value;
        }
        if (request.Currency is not null) existing.Currency = request.Currency.Trim().ToUpperInvariant();
        if (request.IsActive is not null) existing.IsActive = request.IsActive.Value;

        try
        {
            var updated = await _store.UpdateStructureAsync(existing, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Update,
                Entity = "salary_structures",
                EntityId = id,
                NewValue = new Dictionary<string, object?>
                {
                    ["code"] = updated.Code, ["name"] = updated.Name, ["basicSalary"] = updated.BasicSalary,
                    ["isActive"] = updated.IsActive
                }
            }, cancellationToken);
            return updated;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update salary structure {Id}", id);
            throw AppException.Internal("INTERNAL_ERROR", "failed to update salary structure");
        }
    }

    public async Task DeleteStructureAsync(HttpContext ctx, ActorInfo actor, string id, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        var existing = await _store.GetStructureAsync(id, tenantId, cancellationToken);
        if (existing is null)
            throw AppException.NotFound("SALARY_NOT_FOUND", "salary structure not found");

        try
        {
            await _store.SoftDeleteStructureAsync(id, tenantId, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Delete,
                Entity = "salary_structures",
                EntityId = id,
                OldValue = new Dictionary<string, object?> { ["code"] = existing.Code, ["name"] = existing.Name },
                Metadata = new Dictionary<string, object?> { ["softDelete"] = true }
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete salary structure {Id}", id);
            throw AppException.Internal("INTERNAL_ERROR", "failed to delete salary structure");
        }
    }

    public Task<List<SalaryComponent>> ListComponentsAsync(string structureId, string tenantId, CancellationToken cancellationToken = default) =>
        _store.ListComponentsAsync(structureId, tenantId, cancellationToken);

    public async Task<SalaryComponent> CreateComponentAsync(HttpContext ctx, ActorInfo actor, CreateSalaryComponentRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.StructureId))
            throw AppException.BadRequest("VALIDATION_ERROR", "structureId is required");
        if (string.IsNullOrWhiteSpace(request.ComponentName))
            throw AppException.BadRequest("VALIDATION_ERROR", "component name is required");

        var tenantId = ctx.GetTenantId();
        var structure = await _store.GetStructureAsync(request.StructureId, tenantId, cancellationToken);
        if (structure is null)
            throw AppException.NotFound("SALARY_NOT_FOUND", "salary structure not found");

        if (!Domain.SalaryValues.SalaryComponentTypes.Contains(request.ComponentType))
            throw AppException.BadRequest("VALIDATION_ERROR", $"componentType must be one of: {string.Join(", ", Domain.SalaryValues.SalaryComponentTypes)}");
        if (!Domain.SalaryValues.SalaryAmountTypes.Contains(request.AmountType))
            throw AppException.BadRequest("VALIDATION_ERROR", $"amountType must be one of: {string.Join(", ", Domain.SalaryValues.SalaryAmountTypes)}");
        if (request.Value < 0)
            throw AppException.BadRequest("VALIDATION_ERROR", "value cannot be negative");

        var component = new SalaryComponent
        {
            StructureId = request.StructureId.Trim(),
            ComponentType = request.ComponentType,
            ComponentName = request.ComponentName.Trim(),
            AmountType = request.AmountType,
            Value = request.Value,
            IsActive = request.IsActive,
            TenantId = tenantId
        };

        try
        {
            var created = await _store.CreateComponentAsync(component, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Create,
                Entity = "salary_components",
                EntityId = created.Id,
                NewValue = new Dictionary<string, object?>
                {
                    ["structureId"] = created.StructureId, ["componentName"] = created.ComponentName,
                    ["componentType"] = created.ComponentType, ["value"] = created.Value
                }
            }, cancellationToken);
            return created;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create salary component");
            throw AppException.Internal("INTERNAL_ERROR", "failed to create salary component");
        }
    }

    public async Task<SalaryComponent> UpdateComponentAsync(HttpContext ctx, ActorInfo actor, string id, UpdateSalaryComponentRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        var existing = await _store.GetComponentAsync(id, tenantId, cancellationToken);
        if (existing is null)
            throw AppException.NotFound("SALARY_NOT_FOUND", "salary component not found");

        if (!Domain.SalaryValues.SalaryComponentTypes.Contains(request.ComponentType))
            throw AppException.BadRequest("VALIDATION_ERROR", $"componentType must be one of: {string.Join(", ", Domain.SalaryValues.SalaryComponentTypes)}");
        if (!Domain.SalaryValues.SalaryAmountTypes.Contains(request.AmountType))
            throw AppException.BadRequest("VALIDATION_ERROR", $"amountType must be one of: {string.Join(", ", Domain.SalaryValues.SalaryAmountTypes)}");
        if (request.Value < 0)
            throw AppException.BadRequest("VALIDATION_ERROR", "value cannot be negative");

        existing.ComponentType = request.ComponentType;
        existing.ComponentName = request.ComponentName.Trim();
        existing.AmountType = request.AmountType;
        existing.Value = request.Value;
        existing.IsActive = request.IsActive;

        try
        {
            var updated = await _store.UpdateComponentAsync(existing, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Update,
                Entity = "salary_components",
                EntityId = id,
                NewValue = new Dictionary<string, object?>
                {
                    ["componentName"] = updated.ComponentName, ["componentType"] = updated.ComponentType,
                    ["amountType"] = updated.AmountType, ["value"] = updated.Value
                }
            }, cancellationToken);
            return updated;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update salary component {Id}", id);
            throw AppException.Internal("INTERNAL_ERROR", "failed to update salary component");
        }
    }

    public async Task DeleteComponentAsync(HttpContext ctx, ActorInfo actor, string id, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        var existing = await _store.GetComponentAsync(id, tenantId, cancellationToken);
        if (existing is null)
            throw AppException.NotFound("SALARY_NOT_FOUND", "salary component not found");

        try
        {
            await _store.SoftDeleteComponentAsync(id, tenantId, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Delete,
                Entity = "salary_components",
                EntityId = id,
                OldValue = new Dictionary<string, object?> { ["componentName"] = existing.ComponentName, ["componentType"] = existing.ComponentType }
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete salary component {Id}", id);
            throw AppException.Internal("INTERNAL_ERROR", "failed to delete salary component");
        }
    }

    public Task<List<PayrollRun>> ListPayrollRunsAsync(string tenantId, CancellationToken cancellationToken = default) =>
        _store.ListPayrollRunsAsync(tenantId, cancellationToken);

    public async Task<PayrollRun> CreatePayrollRunAsync(HttpContext ctx, ActorInfo actor, CreatePayrollRunRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Period))
            throw AppException.BadRequest("VALIDATION_ERROR", "period is required");
        if (!Domain.SalaryValues.PayrollStatuses.Contains(request.Status))
            throw AppException.BadRequest("VALIDATION_ERROR", $"status must be one of: {string.Join(", ", Domain.SalaryValues.PayrollStatuses)}");

        var tenantId = ctx.GetTenantId();
        var run = new PayrollRun
        {
            Period = request.Period.Trim(),
            Status = request.Status,
            TotalGross = request.TotalGross,
            TotalDeductions = request.TotalDeductions,
            TotalNet = request.TotalNet,
            EmployeeCount = request.EmployeeCount,
            TenantId = tenantId
        };

        try
        {
            var created = await _store.CreatePayrollRunAsync(run, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Create,
                Entity = "payroll_runs",
                EntityId = created.Id,
                NewValue = new Dictionary<string, object?>
                {
                    ["period"] = created.Period, ["status"] = created.Status,
                    ["totalGross"] = created.TotalGross, ["totalNet"] = created.TotalNet
                }
            }, cancellationToken);
            return created;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create payroll run");
            throw AppException.Internal("INTERNAL_ERROR", "failed to create payroll run");
        }
    }
}
