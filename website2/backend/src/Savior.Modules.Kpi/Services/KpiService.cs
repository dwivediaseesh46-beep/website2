using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Savior.BuildingBlocks.Auditing;
using Savior.BuildingBlocks.Errors;
using Savior.BuildingBlocks.Http;
using Savior.Modules.Kpi.Data;
using Savior.Modules.Kpi.Domain;

namespace Savior.Modules.Kpi.Services;

public sealed class CreateKpiMetricRequest
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Formula { get; set; } = "";
    public string TargetType { get; set; } = "";
    public string Unit { get; set; } = "";
    public bool IsActive { get; set; } = true;
}

public sealed class UpdateKpiMetricRequest
{
    public string? Code { get; set; }
    public string? Name { get; set; }
    public string? Description { get; set; }
    public string? Formula { get; set; }
    public string? TargetType { get; set; }
    public string? Unit { get; set; }
    public bool? IsActive { get; set; }
}

public sealed class CreateKpiTargetRequest
{
    public string MetricId { get; set; } = "";
    public string Period { get; set; } = "";
    public decimal TargetValue { get; set; }
    public decimal ActualValue { get; set; }
}

public sealed class UpdateKpiTargetRequest
{
    public decimal TargetValue { get; set; }
    public decimal ActualValue { get; set; }
}

public sealed class CreateKpiResultRequest
{
    public string MetricId { get; set; } = "";
    public string Period { get; set; } = "";
    public decimal AchievedValue { get; set; }
    public decimal TargetValue { get; set; }
}

public sealed partial class KpiService
{
    private readonly IKpiStore _store;
    private readonly IAuditWriter _audit;
    private readonly ILogger<KpiService> _logger;

    public KpiService(IKpiStore store, IAuditWriter audit, ILogger<KpiService> logger)
    {
        _store = store;
        _audit = audit;
        _logger = logger;
    }

    public Task<List<KpiMetric>> ListMetricsAsync(string tenantId, bool includeInactive = false, CancellationToken cancellationToken = default) =>
        _store.ListMetricsAsync(tenantId, includeInactive, cancellationToken);

    public Task<KpiMetric?> GetMetricAsync(string id, string tenantId, CancellationToken cancellationToken = default) =>
        _store.GetMetricAsync(id, tenantId, cancellationToken);

    public async Task<KpiMetric> CreateMetricAsync(HttpContext ctx, ActorInfo actor, CreateKpiMetricRequest request, CancellationToken cancellationToken = default)
    {
        var code = (request.Code ?? "").Trim().ToLowerInvariant();
        var name = (request.Name ?? "").Trim();
        var description = (request.Description ?? "").Trim();
        var formula = (request.Formula ?? "").Trim();
        var targetType = (request.TargetType ?? "").Trim();
        var unit = (request.Unit ?? "").Trim();

        if (code.Length == 0 || code.Length > 60)
            throw AppException.BadRequest("VALIDATION_ERROR", "code required (max 60 chars)");
        if (!System.Text.RegularExpressions.Regex.IsMatch(code, @"^[a-z][a-z0-9_]*$"))
            throw AppException.BadRequest("VALIDATION_ERROR", "code must start with a letter; lowercase letters, digits, underscore");
        if (name.Length == 0 || name.Length > 100)
            throw AppException.BadRequest("VALIDATION_ERROR", "name required (max 100 chars)");
        if (description.Length > 500)
            throw AppException.BadRequest("VALIDATION_ERROR", "description too long (max 500 chars)");

        var tenantId = ctx.GetTenantId();
        var existing = (await _store.ListMetricsAsync(tenantId, true, cancellationToken))
            .FirstOrDefault(m => m.Code.Equals(code, StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
            throw AppException.Conflict("DUPLICATE_KPI", "a KPI metric with this code already exists");

        var metric = new KpiMetric
        {
            Code = code,
            Name = name,
            Description = description,
            Formula = formula,
            TargetType = targetType,
            Unit = unit,
            IsActive = request.IsActive,
            TenantId = tenantId
        };

        try
        {
            var created = await _store.CreateMetricAsync(metric, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Create,
                Entity = "kpi_metrics",
                EntityId = created.Id,
                NewValue = new Dictionary<string, object?>
                {
                    ["code"] = created.Code, ["name"] = created.Name, ["targetType"] = created.TargetType,
                    ["unit"] = created.Unit, ["isActive"] = created.IsActive
                }
            }, cancellationToken);
            return created;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create KPI metric");
            throw AppException.Internal("INTERNAL_ERROR", "failed to create KPI metric");
        }
    }

    public async Task<KpiMetric> UpdateMetricAsync(HttpContext ctx, ActorInfo actor, string id, UpdateKpiMetricRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        var existing = await _store.GetMetricAsync(id, tenantId, cancellationToken);
        if (existing is null)
            throw AppException.NotFound("KPI_NOT_FOUND", "KPI metric not found");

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
        if (request.Formula is not null) existing.Formula = request.Formula.Trim();
        if (request.TargetType is not null) existing.TargetType = request.TargetType.Trim();
        if (request.Unit is not null) existing.Unit = request.Unit.Trim();
        if (request.IsActive is not null) existing.IsActive = request.IsActive.Value;

        try
        {
            var updated = await _store.UpdateMetricAsync(existing, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Update,
                Entity = "kpi_metrics",
                EntityId = id,
                NewValue = new Dictionary<string, object?>
                {
                    ["code"] = updated.Code, ["name"] = updated.Name, ["isActive"] = updated.IsActive
                }
            }, cancellationToken);
            return updated;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update KPI metric {Id}", id);
            throw AppException.Internal("INTERNAL_ERROR", "failed to update KPI metric");
        }
    }

    public async Task DeleteMetricAsync(HttpContext ctx, ActorInfo actor, string id, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        var existing = await _store.GetMetricAsync(id, tenantId, cancellationToken);
        if (existing is null)
            throw AppException.NotFound("KPI_NOT_FOUND", "KPI metric not found");

        try
        {
            await _store.SoftDeleteMetricAsync(id, tenantId, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Delete,
                Entity = "kpi_metrics",
                EntityId = id,
                OldValue = new Dictionary<string, object?> { ["code"] = existing.Code, ["name"] = existing.Name },
                Metadata = new Dictionary<string, object?> { ["softDelete"] = true }
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete KPI metric {Id}", id);
            throw AppException.Internal("INTERNAL_ERROR", "failed to delete KPI metric");
        }
    }

    public Task<List<KpiTarget>> ListTargetsAsync(string metricId, string tenantId, CancellationToken cancellationToken = default) =>
        _store.ListTargetsAsync(metricId, tenantId, cancellationToken);

    public async Task<KpiTarget> CreateTargetAsync(HttpContext ctx, ActorInfo actor, CreateKpiTargetRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.MetricId))
            throw AppException.BadRequest("VALIDATION_ERROR", "metricId is required");
        if (string.IsNullOrWhiteSpace(request.Period))
            throw AppException.BadRequest("VALIDATION_ERROR", "period is required");

        var tenantId = ctx.GetTenantId();
        var metric = await _store.GetMetricAsync(request.MetricId, tenantId, cancellationToken);
        if (metric is null)
            throw AppException.NotFound("KPI_NOT_FOUND", "KPI metric not found");

        var target = new KpiTarget
        {
            MetricId = request.MetricId.Trim(),
            Period = request.Period.Trim(),
            TargetValue = request.TargetValue,
            ActualValue = request.ActualValue,
            TenantId = tenantId
        };

        try
        {
            var created = await _store.CreateTargetAsync(target, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Create,
                Entity = "kpi_targets",
                EntityId = created.Id,
                NewValue = new Dictionary<string, object?>
                {
                    ["metricId"] = created.MetricId, ["period"] = created.Period,
                    ["targetValue"] = created.TargetValue, ["actualValue"] = created.ActualValue
                }
            }, cancellationToken);
            return created;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create KPI target");
            throw AppException.Internal("INTERNAL_ERROR", "failed to create KPI target");
        }
    }

    public async Task<KpiTarget> UpdateTargetAsync(HttpContext ctx, ActorInfo actor, string id, UpdateKpiTargetRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        var existing = await _store.GetTargetAsync(id, tenantId, cancellationToken);
        if (existing is null)
            throw AppException.NotFound("KPI_NOT_FOUND", "KPI target not found");

        existing.TargetValue = request.TargetValue;
        existing.ActualValue = request.ActualValue;

        try
        {
            var updated = await _store.UpdateTargetAsync(existing, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Update,
                Entity = "kpi_targets",
                EntityId = id,
                NewValue = new Dictionary<string, object?>
                {
                    ["targetValue"] = updated.TargetValue, ["actualValue"] = updated.ActualValue
                }
            }, cancellationToken);
            return updated;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update KPI target {Id}", id);
            throw AppException.Internal("INTERNAL_ERROR", "failed to update KPI target");
        }
    }

    public async Task DeleteTargetAsync(HttpContext ctx, ActorInfo actor, string id, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        var existing = await _store.GetTargetAsync(id, tenantId, cancellationToken);
        if (existing is null)
            throw AppException.NotFound("KPI_NOT_FOUND", "KPI target not found");

        try
        {
            await _store.SoftDeleteTargetAsync(id, tenantId, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Delete,
                Entity = "kpi_targets",
                EntityId = id,
                OldValue = new Dictionary<string, object?> { ["metricId"] = existing.MetricId, ["period"] = existing.Period }
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete KPI target {Id}", id);
            throw AppException.Internal("INTERNAL_ERROR", "failed to delete KPI target");
        }
    }

    public Task<List<KpiResult>> ListResultsAsync(string tenantId, string? metricId = null, string? period = null, CancellationToken cancellationToken = default) =>
        _store.ListResultsAsync(tenantId, metricId, period, cancellationToken);

    public async Task<KpiResult> CreateResultAsync(HttpContext ctx, ActorInfo actor, CreateKpiResultRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.MetricId))
            throw AppException.BadRequest("VALIDATION_ERROR", "metricId is required");
        if (string.IsNullOrWhiteSpace(request.Period))
            throw AppException.BadRequest("VALIDATION_ERROR", "period is required");

        var tenantId = ctx.GetTenantId();
        var metric = await _store.GetMetricAsync(request.MetricId, tenantId, cancellationToken);
        if (metric is null)
            throw AppException.NotFound("KPI_NOT_FOUND", "KPI metric not found");

        var achievementPercent = request.TargetValue > 0 ? (request.AchievedValue / request.TargetValue) * 100 : 0;

        var result = new KpiResult
        {
            MetricId = request.MetricId.Trim(),
            Period = request.Period.Trim(),
            AchievedValue = request.AchievedValue,
            TargetValue = request.TargetValue,
            AchievementPercent = Math.Round(achievementPercent, 2),
            TenantId = tenantId
        };

        try
        {
            var created = await _store.CreateResultAsync(result, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Create,
                Entity = "kpi_results",
                EntityId = created.Id,
                NewValue = new Dictionary<string, object?>
                {
                    ["metricId"] = created.MetricId, ["period"] = created.Period,
                    ["achievedValue"] = created.AchievedValue, ["status"] = created.Status
                }
            }, cancellationToken);
            return created;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create KPI result");
            throw AppException.Internal("INTERNAL_ERROR", "failed to create KPI result");
        }
    }
}
