using Npgsql;
using Savior.BuildingBlocks.Common;
using Savior.BuildingBlocks.Tenancy;
using Savior.Infrastructure.Persistence;
using Savior.Modules.Kpi.Domain;

namespace Savior.Modules.Kpi.Data;

public interface IKpiStore
{
    Task<List<KpiMetric>> ListMetricsAsync(string tenantId, bool includeInactive = false, CancellationToken cancellationToken = default);
    Task<KpiMetric?> GetMetricAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<KpiMetric> CreateMetricAsync(KpiMetric metric, string actorId, CancellationToken cancellationToken = default);
    Task<KpiMetric> UpdateMetricAsync(KpiMetric metric, string actorId, CancellationToken cancellationToken = default);
    Task SoftDeleteMetricAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default);

    Task<List<KpiTarget>> ListTargetsAsync(string metricId, string tenantId, CancellationToken cancellationToken = default);
    Task<KpiTarget?> GetTargetAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<KpiTarget> CreateTargetAsync(KpiTarget target, string actorId, CancellationToken cancellationToken = default);
    Task<KpiTarget> UpdateTargetAsync(KpiTarget target, string actorId, CancellationToken cancellationToken = default);
    Task SoftDeleteTargetAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default);

    Task<List<KpiResult>> ListResultsAsync(string tenantId, string? metricId = null, string? period = null, CancellationToken cancellationToken = default);
    Task<KpiResult?> GetResultAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<KpiResult> CreateResultAsync(KpiResult result, string actorId, CancellationToken cancellationToken = default);

    // Appraisal cycles
    Task<List<AppraisalCycle>> ListAppraisalCyclesAsync(string tenantId, bool includeInactive = false, CancellationToken cancellationToken = default);
    Task<AppraisalCycle?> GetAppraisalCycleAsync(string id, string tenantId, CancellationToken cancellationToken = default);

    // Competency frameworks
    Task<List<CompetencyFramework>> ListCompetencyFrameworksAsync(string tenantId, bool includeInactive = false, CancellationToken cancellationToken = default);
    Task<CompetencyFramework?> GetCompetencyFrameworkAsync(string id, string tenantId, CancellationToken cancellationToken = default);

    // Competencies
    Task<List<Competency>> ListCompetenciesAsync(string tenantId, string? frameworkId = null, CancellationToken cancellationToken = default);
    Task<Competency?> GetCompetencyAsync(string id, string tenantId, CancellationToken cancellationToken = default);

    // Competency levels
    Task<List<CompetencyLevel>> ListCompetencyLevelsAsync(string tenantId, string competencyId, CancellationToken cancellationToken = default);
    Task<CompetencyLevel?> GetCompetencyLevelAsync(string id, string tenantId, CancellationToken cancellationToken = default);

    // Rating scales
    Task<List<RatingScale>> ListRatingScalesAsync(string tenantId, bool includeInactive = false, CancellationToken cancellationToken = default);
    Task<RatingScale?> GetRatingScaleAsync(string id, string tenantId, CancellationToken cancellationToken = default);

    // Rating scale levels
    Task<List<RatingScaleLevel>> ListRatingScaleLevelsAsync(string tenantId, string scaleId, CancellationToken cancellationToken = default);
    Task<RatingScaleLevel?> GetRatingScaleLevelAsync(string id, string tenantId, CancellationToken cancellationToken = default);

    // Appraisal templates
    Task<List<AppraisalTemplate>> ListAppraisalTemplatesAsync(string tenantId, bool includeInactive = false, CancellationToken cancellationToken = default);
    Task<AppraisalTemplate?> GetAppraisalTemplateAsync(string id, string tenantId, CancellationToken cancellationToken = default);

    // Appraisals
    Task<List<Appraisal>> ListAppraisalsAsync(string tenantId, string? cycleId = null, string? employeeId = null, CancellationToken cancellationToken = default);
    Task<Appraisal?> GetAppraisalAsync(string id, string tenantId, CancellationToken cancellationToken = default);

    // Appraisal feedback
    Task<List<AppraisalFeedback>> ListAppraisalFeedbackAsync(string tenantId, string appraisalId, CancellationToken cancellationToken = default);
    Task<AppraisalFeedback?> GetAppraisalFeedbackAsync(string id, string tenantId, CancellationToken cancellationToken = default);

    // Appraisal goals
    Task<List<AppraisalGoal>> ListAppraisalGoalsAsync(string tenantId, string appraisalId, CancellationToken cancellationToken = default);
    Task<AppraisalGoal?> GetAppraisalGoalAsync(string id, string tenantId, CancellationToken cancellationToken = default);

    // Calibration sessions
    Task<List<CalibrationSession>> ListCalibrationSessionsAsync(string tenantId, string cycleId, CancellationToken cancellationToken = default);
    Task<CalibrationSession?> GetCalibrationSessionAsync(string id, string tenantId, CancellationToken cancellationToken = default);
}

public sealed partial class KpiRepository : IKpiStore
{
    private const string MetricSelect = """
        SELECT id, code, name, description, formula, target_type, unit, is_active,
            tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at, updated_at, deleted_at
        FROM kpi_metrics
        """;

    private const string TargetSelect = """
        SELECT id, metric_id, period, target_value, actual_value, tenant_id, COALESCE(created_id, ''), created_date
        FROM kpi_targets
        """;

    private const string ResultSelect = """
        SELECT id, metric_id, period, achieved_value, target_value, achievement_percent, status, tenant_id, COALESCE(created_id, ''), created_date
        FROM kpi_results
        """;

    private readonly IDatabaseConnectionFactory _factory;

    public KpiRepository(IDatabaseConnectionFactory factory) => _factory = factory;

    public async Task<List<KpiMetric>> ListMetricsAsync(string tenantId, bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        var metrics = new List<KpiMetric>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        var sql = MetricSelect + " WHERE tenant_id = @p1 AND deleted_at IS NULL";
        if (!includeInactive) sql += " AND is_active = true";
        sql += " ORDER BY code ASC";
        command.CommandText = sql;
        command.Parameters.Add(new NpgsqlParameter("p1", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            metrics.Add(ReadMetric(reader));
        return metrics;
    }

    public async Task<KpiMetric?> GetMetricAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = MetricSelect + " WHERE id = @p1 AND tenant_id = @p2 AND deleted_at IS NULL";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadMetric(reader) : null;
    }

    public async Task<KpiMetric> CreateMetricAsync(KpiMetric metric, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(metric.TenantId);
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        var newId = Guid.NewGuid().ToString();

        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO kpi_metrics (id, code, name, description, formula, target_type, unit, is_active,
                tenant_id, created_id, updated_id, created_date, updated_date, created_at, updated_at)
            VALUES (@p1, @p2, @p3, @p4, @p5, @p6, @p7, @p8, @p9, @p10, @p10, @p11, @p11, @p12, @p12)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(newId)));
        command.Parameters.Add(new NpgsqlParameter("p2", metric.Code));
        command.Parameters.Add(new NpgsqlParameter("p3", metric.Name));
        command.Parameters.Add(new NpgsqlParameter("p4", metric.Description));
        command.Parameters.Add(new NpgsqlParameter("p5", metric.Formula));
        command.Parameters.Add(new NpgsqlParameter("p6", metric.TargetType));
        command.Parameters.Add(new NpgsqlParameter("p7", metric.Unit));
        command.Parameters.Add(new NpgsqlParameter("p8", metric.IsActive));
        command.Parameters.Add(new NpgsqlParameter("p9", tenantId));
        command.Parameters.Add(new NpgsqlParameter("p10", actorId));
        command.Parameters.Add(new NpgsqlParameter("p11", now));
        command.Parameters.Add(new NpgsqlParameter("p12", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);

        metric.Id = newId;
        metric.TenantId = tenantId;
        metric.CreatedId = actorId;
        metric.UpdatedId = actorId;
        metric.CreatedDate = nowText;
        metric.UpdatedDate = nowText;
        metric.CreatedAt = nowText;
        metric.UpdatedAt = nowText;
        return metric;
    }

    public async Task<KpiMetric> UpdateMetricAsync(KpiMetric metric, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(metric.TenantId);
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);

        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE kpi_metrics SET code = @p2, name = @p3, description = @p4, formula = @p5, target_type = @p6,
                unit = @p7, is_active = @p8, updated_id = @p9, updated_date = @p10, updated_at = @p10
            WHERE id = @p1 AND tenant_id = @p11 AND deleted_at IS NULL
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(metric.Id)));
        command.Parameters.Add(new NpgsqlParameter("p2", metric.Code));
        command.Parameters.Add(new NpgsqlParameter("p3", metric.Name));
        command.Parameters.Add(new NpgsqlParameter("p4", metric.Description));
        command.Parameters.Add(new NpgsqlParameter("p5", metric.Formula));
        command.Parameters.Add(new NpgsqlParameter("p6", metric.TargetType));
        command.Parameters.Add(new NpgsqlParameter("p7", metric.Unit));
        command.Parameters.Add(new NpgsqlParameter("p8", metric.IsActive));
        command.Parameters.Add(new NpgsqlParameter("p9", actorId));
        command.Parameters.Add(new NpgsqlParameter("p10", now));
        command.Parameters.Add(new NpgsqlParameter("p11", nowText));
        command.Parameters.Add(new NpgsqlParameter("p12", tenantId));
        await command.ExecuteNonQueryAsync(cancellationToken);

        metric.TenantId = tenantId;
        metric.UpdatedId = actorId;
        metric.UpdatedDate = nowText;
        metric.UpdatedAt = nowText;
        return metric;
    }

    public async Task SoftDeleteMetricAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return;
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);

        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE kpi_metrics SET deleted_at = @p2, updated_id = @p3, updated_date = @p4, updated_at = @p4
            WHERE id = @p1 AND tenant_id = @p5 AND deleted_at IS NULL
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", now));
        command.Parameters.Add(new NpgsqlParameter("p3", actorId));
        command.Parameters.Add(new NpgsqlParameter("p4", now));
        command.Parameters.Add(new NpgsqlParameter("p5", nowText));
        command.Parameters.Add(new NpgsqlParameter("p6", TenantContext.TenantOrDefault(tenantId)));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<List<KpiTarget>> ListTargetsAsync(string metricId, string tenantId, CancellationToken cancellationToken = default)
    {
        var targets = new List<KpiTarget>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = TargetSelect + " WHERE metric_id = @p1 AND tenant_id = @p2 ORDER BY period ASC";
        command.Parameters.Add(new NpgsqlParameter("p1", metricId));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            targets.Add(ReadTarget(reader));
        return targets;
    }

    public async Task<KpiTarget?> GetTargetAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = TargetSelect + " WHERE id = @p1 AND tenant_id = @p2";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadTarget(reader) : null;
    }

    public async Task<KpiTarget> CreateTargetAsync(KpiTarget target, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(target.TenantId);
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        var newId = Guid.NewGuid().ToString();

        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO kpi_targets (id, metric_id, period, target_value, actual_value, tenant_id, created_id, created_date)
            VALUES (@p1, @p2, @p3, @p4, @p5, @p6, @p7, @p8)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(newId)));
        command.Parameters.Add(new NpgsqlParameter("p2", target.MetricId));
        command.Parameters.Add(new NpgsqlParameter("p3", target.Period));
        command.Parameters.Add(new NpgsqlParameter("p4", target.TargetValue));
        command.Parameters.Add(new NpgsqlParameter("p5", target.ActualValue));
        command.Parameters.Add(new NpgsqlParameter("p6", tenantId));
        command.Parameters.Add(new NpgsqlParameter("p7", actorId));
        command.Parameters.Add(new NpgsqlParameter("p8", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);

        target.Id = newId;
        target.TenantId = tenantId;
        target.CreatedId = actorId;
        target.CreatedDate = nowText;
        return target;
    }

    public async Task<KpiTarget> UpdateTargetAsync(KpiTarget target, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(target.TenantId);
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);

        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE kpi_targets SET target_value = @p2, actual_value = @p3 WHERE id = @p1 AND tenant_id = @p4
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(target.Id)));
        command.Parameters.Add(new NpgsqlParameter("p2", target.TargetValue));
        command.Parameters.Add(new NpgsqlParameter("p3", target.ActualValue));
        command.Parameters.Add(new NpgsqlParameter("p4", tenantId));
        await command.ExecuteNonQueryAsync(cancellationToken);

        target.TenantId = tenantId;
        return target;
    }

    public async Task SoftDeleteTargetAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default)
    {
        // Targets are hard-deleted for simplicity (no deleted_at column on kpi_targets)
        if (!Guid.TryParse(id, out var guid)) return;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM kpi_targets WHERE id = @p1 AND tenant_id = @p2";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<List<KpiResult>> ListResultsAsync(string tenantId, string? metricId = null, string? period = null, CancellationToken cancellationToken = default)
    {
        var results = new List<KpiResult>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        var sql = ResultSelect + " WHERE tenant_id = @p1";
        var paramIndex = 2;
        if (!string.IsNullOrEmpty(metricId))
        {
            sql += $" AND metric_id = @p{paramIndex++}";
            command.Parameters.Add(new NpgsqlParameter($"p{paramIndex - 1}", metricId));
        }
        if (!string.IsNullOrEmpty(period))
        {
            sql += $" AND period = @p{paramIndex++}";
            command.Parameters.Add(new NpgsqlParameter($"p{paramIndex - 1}", period));
        }
        sql += " ORDER BY period DESC, created_date DESC";
        command.CommandText = sql;
        command.Parameters.Add(new NpgsqlParameter("p1", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            results.Add(ReadResult(reader));
        return results;
    }

    public async Task<KpiResult?> GetResultAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = ResultSelect + " WHERE id = @p1 AND tenant_id = @p2";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadResult(reader) : null;
    }

    public async Task<KpiResult> CreateResultAsync(KpiResult result, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(result.TenantId);
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        var newId = Guid.NewGuid().ToString();

        var status = result.AchievementPercent >= 100 ? "achieved" :
                     result.AchievementPercent >= 90 ? "on_track" :
                     result.AchievementPercent >= 70 ? "at_risk" : "off_track";

        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO kpi_results (id, metric_id, period, achieved_value, target_value, achievement_percent, status, tenant_id, created_id, created_date)
            VALUES (@p1, @p2, @p3, @p4, @p5, @p6, @p7, @p8, @p9, @p10)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(newId)));
        command.Parameters.Add(new NpgsqlParameter("p2", result.MetricId));
        command.Parameters.Add(new NpgsqlParameter("p3", result.Period));
        command.Parameters.Add(new NpgsqlParameter("p4", result.AchievedValue));
        command.Parameters.Add(new NpgsqlParameter("p5", result.TargetValue));
        command.Parameters.Add(new NpgsqlParameter("p6", result.AchievementPercent));
        command.Parameters.Add(new NpgsqlParameter("p7", status));
        command.Parameters.Add(new NpgsqlParameter("p8", tenantId));
        command.Parameters.Add(new NpgsqlParameter("p9", actorId));
        command.Parameters.Add(new NpgsqlParameter("p10", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);

        result.Id = newId;
        result.TenantId = tenantId;
        result.CreatedId = actorId;
        result.CreatedDate = nowText;
        result.Status = status;
        return result;
    }

    private static KpiMetric ReadMetric(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0).ToString(),
        Code = reader.GetString(1),
        Name = reader.GetString(2),
        Description = reader.GetString(3),
        Formula = reader.GetString(4),
        TargetType = reader.GetString(5),
        Unit = reader.GetString(6),
        IsActive = reader.GetBoolean(7),
        TenantId = reader.GetString(8),
        CreatedId = reader.GetString(9),
        UpdatedId = reader.GetString(10),
        CreatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(11)),
        UpdatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(12)),
        CreatedAt = reader.GetString(13),
        UpdatedAt = reader.GetString(14),
        DeletedAt = reader.IsDBNull(15) ? null : TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(15))
    };

    private static KpiTarget ReadTarget(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0).ToString(),
        MetricId = reader.GetString(1),
        Period = reader.GetString(2),
        TargetValue = reader.GetDecimal(3),
        ActualValue = reader.GetDecimal(4),
        TenantId = reader.GetString(5),
        CreatedId = reader.GetString(6),
        CreatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(7))
    };

    private static KpiResult ReadResult(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0).ToString(),
        MetricId = reader.GetString(1),
        Period = reader.GetString(2),
        AchievedValue = reader.GetDecimal(3),
        TargetValue = reader.GetDecimal(4),
        AchievementPercent = reader.GetDecimal(5),
        Status = reader.GetString(6),
        TenantId = reader.GetString(7),
        CreatedId = reader.GetString(8),
        CreatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(9))
    };
}
