using Npgsql;
using Savior.BuildingBlocks.Common;
using Savior.BuildingBlocks.Tenancy;
using Savior.Infrastructure.Persistence;
using Savior.Modules.Kpi.Domain;

namespace Savior.Modules.Kpi.Data;

public sealed partial class KpiRepository
{
    private const string CycleSelect = """
        SELECT id, code, name, description, cycle_type, start_date, end_date,
            self_assessment_start, self_assessment_end, manager_review_start, manager_review_end,
            peer_review_start, peer_review_end, calibration_start, calibration_end,
            status, is_active, tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at, updated_at, deleted_at
        FROM appraisal_cycles
        """;

    private const string FrameworkSelect = """
        SELECT id, code, name, description, version, is_default, is_active,
            tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at, updated_at, deleted_at
        FROM competency_frameworks
        """;

    private const string CompetencySelect = """
        SELECT id, framework_id, parent_id, code, name, description, category, weight, level, sort_order, is_active,
            tenant_id, COALESCE(created_id, ''), created_date
        FROM competencies
        """;

    private const string CompetencyLevelSelect = """
        SELECT id, competency_id, level, label, description, behavioral_indicators, score_min, score_max,
            tenant_id, COALESCE(created_id, ''), created_date
        FROM competency_levels
        """;

    private const string RatingScaleSelect = """
        SELECT id, code, name, description, min_score, max_score, is_default,
            tenant_id, COALESCE(created_id, ''), created_date
        FROM rating_scales
        """;

    private const string RatingScaleLevelSelect = """
        SELECT id, scale_id, level, label, description, score_value, color,
            tenant_id, COALESCE(created_id, ''), created_date
        FROM rating_scale_levels
        """;

    private const string TemplateSelect = """
        SELECT id, code, name, description, template_type, framework_id, scale_id, sections,
            is_default, is_active, tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at, updated_at, deleted_at
        FROM appraisal_templates
        """;

    private const string AppraisalSelect = """
        SELECT id, cycle_id, employee_id, manager_id, template_id, status, self_score, manager_score,
            peer_score, final_score, overall_rating, strengths, improvement_areas, goals,
            tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at, updated_at, deleted_at
        FROM appraisals
        """;

    private const string FeedbackSelect = """
        SELECT id, appraisal_id, reviewer_id, reviewer_type, relationship, competency_id, rating,
            comments, strengths, improvement_areas, status, submitted_at,
            tenant_id, COALESCE(created_id, ''), created_date
        FROM appraisal_feedback
        """;

    private const string GoalSelect = """
        SELECT id, appraisal_id, title, description, goal_type, target_date, status, progress,
            tenant_id, COALESCE(created_id, ''), created_date
        FROM appraisal_goals
        """;

    private const string CalibrationSelect = """
        SELECT id, cycle_id, name, description, facilitator_id, participants, status,
            scheduled_at, completed_at, tenant_id, COALESCE(created_id, ''), created_date
        FROM calibration_sessions
        """;

    // ---------- Appraisal cycles ----------
    public async Task<List<AppraisalCycle>> ListAppraisalCyclesAsync(string tenantId, bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        var cycles = new List<AppraisalCycle>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        var sql = CycleSelect + " WHERE tenant_id = @p1 AND deleted_at IS NULL";
        if (!includeInactive) sql += " AND is_active = true";
        sql += " ORDER BY start_date DESC";
        command.CommandText = sql;
        command.Parameters.Add(new NpgsqlParameter("p1", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            cycles.Add(ReadAppraisalCycle(reader));
        return cycles;
    }

    public async Task<AppraisalCycle?> GetAppraisalCycleAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = CycleSelect + " WHERE id = @p1 AND tenant_id = @p2 AND deleted_at IS NULL";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadAppraisalCycle(reader) : null;
    }

    public async Task<AppraisalCycle> CreateAppraisalCycleAsync(AppraisalCycle cycle, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(cycle.TenantId);
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        var newId = Guid.NewGuid().ToString();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO appraisal_cycles (id, code, name, description, cycle_type, start_date, end_date,
                self_assessment_start, self_assessment_end, manager_review_start, manager_review_end,
                peer_review_start, peer_review_end, calibration_start, calibration_end,
                status, is_active, tenant_id, created_id, created_date, updated_date, created_at, updated_at)
            VALUES (@p1, @p2, @p3, @p4, @p5, @p6, @p7, @p8, @p9, @p10, @p11, @p12, @p13, @p14, @p15, @p16, @p17, @p18, @p19, @p19, @p19, @p19)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(newId)));
        command.Parameters.Add(new NpgsqlParameter("p2", cycle.Code));
        command.Parameters.Add(new NpgsqlParameter("p3", cycle.Name));
        command.Parameters.Add(new NpgsqlParameter("p4", cycle.Description));
        command.Parameters.Add(new NpgsqlParameter("p5", cycle.CycleType));
        command.Parameters.Add(new NpgsqlParameter("p6", cycle.StartDate));
        command.Parameters.Add(new NpgsqlParameter("p7", cycle.EndDate));
        command.Parameters.Add(new NpgsqlParameter("p8", (object?)cycle.SelfAssessmentStart ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p9", (object?)cycle.SelfAssessmentEnd ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p10", (object?)cycle.ManagerReviewStart ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p11", (object?)cycle.ManagerReviewEnd ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p12", (object?)cycle.PeerReviewStart ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p13", (object?)cycle.PeerReviewEnd ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p14", (object?)cycle.CalibrationStart ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p15", (object?)cycle.CalibrationEnd ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p16", cycle.Status));
        command.Parameters.Add(new NpgsqlParameter("p17", cycle.IsActive));
        command.Parameters.Add(new NpgsqlParameter("p18", tenantId));
        command.Parameters.Add(new NpgsqlParameter("p19", actorId));
        command.Parameters.Add(new NpgsqlParameter("p20", nowText));
        command.Parameters.Add(new NpgsqlParameter("p21", nowText));
        command.Parameters.Add(new NpgsqlParameter("p22", nowText));
        command.Parameters.Add(new NpgsqlParameter("p23", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);
        cycle.Id = newId;
        cycle.TenantId = tenantId;
        cycle.CreatedId = actorId;
        cycle.CreatedDate = nowText;
        cycle.UpdatedDate = nowText;
        cycle.CreatedAt = nowText;
        cycle.UpdatedAt = nowText;
        return cycle;
    }

    public async Task<AppraisalCycle> UpdateAppraisalCycleAsync(AppraisalCycle cycle, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(cycle.TenantId);
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE appraisal_cycles SET code = @p2, name = @p3, description = @p4, cycle_type = @p5,
                start_date = @p6, end_date = @p7, self_assessment_start = @p8, self_assessment_end = @p9,
                manager_review_start = @p10, manager_review_end = @p11, peer_review_start = @p12, peer_review_end = @p13,
                calibration_start = @p14, calibration_end = @p15, status = @p16, is_active = @p17,
                updated_id = @p18, updated_date = @p19, updated_at = @p19
            WHERE id = @p1 AND tenant_id = @p20 AND deleted_at IS NULL
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(cycle.Id)));
        command.Parameters.Add(new NpgsqlParameter("p2", cycle.Code));
        command.Parameters.Add(new NpgsqlParameter("p3", cycle.Name));
        command.Parameters.Add(new NpgsqlParameter("p4", cycle.Description));
        command.Parameters.Add(new NpgsqlParameter("p5", cycle.CycleType));
        command.Parameters.Add(new NpgsqlParameter("p6", cycle.StartDate));
        command.Parameters.Add(new NpgsqlParameter("p7", cycle.EndDate));
        command.Parameters.Add(new NpgsqlParameter("p8", (object?)cycle.SelfAssessmentStart ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p9", (object?)cycle.SelfAssessmentEnd ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p10", (object?)cycle.ManagerReviewStart ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p11", (object?)cycle.ManagerReviewEnd ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p12", (object?)cycle.PeerReviewStart ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p13", (object?)cycle.PeerReviewEnd ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p14", (object?)cycle.CalibrationStart ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p15", (object?)cycle.CalibrationEnd ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p16", cycle.Status));
        command.Parameters.Add(new NpgsqlParameter("p17", cycle.IsActive));
        command.Parameters.Add(new NpgsqlParameter("p18", actorId));
        command.Parameters.Add(new NpgsqlParameter("p19", nowText));
        command.Parameters.Add(new NpgsqlParameter("p20", nowText));
        command.Parameters.Add(new NpgsqlParameter("p21", tenantId));
        await command.ExecuteNonQueryAsync(cancellationToken);
        cycle.UpdatedId = actorId;
        cycle.UpdatedDate = nowText;
        cycle.UpdatedAt = nowText;
        return cycle;
    }

    public async Task SoftDeleteAppraisalCycleAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return;
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "UPDATE appraisal_cycles SET deleted_at = @p1, updated_id = @p2, updated_date = @p3, updated_at = @p3 WHERE id = @p4 AND tenant_id = @p5";
        command.Parameters.Add(new NpgsqlParameter("p1", now));
        command.Parameters.Add(new NpgsqlParameter("p2", actorId));
        command.Parameters.Add(new NpgsqlParameter("p3", nowText));
        command.Parameters.Add(new NpgsqlParameter("p4", guid));
        command.Parameters.Add(new NpgsqlParameter("p5", TenantContext.TenantOrDefault(tenantId)));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    // ---------- Competency frameworks ----------
    public async Task<List<CompetencyFramework>> ListCompetencyFrameworksAsync(string tenantId, bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        var frameworks = new List<CompetencyFramework>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        var sql = FrameworkSelect + " WHERE tenant_id = @p1 AND deleted_at IS NULL";
        if (!includeInactive) sql += " AND is_active = true";
        sql += " ORDER BY code ASC";
        command.CommandText = sql;
        command.Parameters.Add(new NpgsqlParameter("p1", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            frameworks.Add(ReadCompetencyFramework(reader));
        return frameworks;
    }

    public async Task<CompetencyFramework?> GetCompetencyFrameworkAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = FrameworkSelect + " WHERE id = @p1 AND tenant_id = @p2 AND deleted_at IS NULL";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadCompetencyFramework(reader) : null;
    }

    public async Task<CompetencyFramework> CreateCompetencyFrameworkAsync(CompetencyFramework framework, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(framework.TenantId);
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        var newId = Guid.NewGuid().ToString();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO competency_frameworks (id, code, name, description, version, is_default, is_active, tenant_id, created_id, created_date, updated_date, created_at, updated_at)
            VALUES (@p1, @p2, @p3, @p4, @p5, @p6, @p7, @p8, @p9, @p10, @p10, @p11, @p11)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(newId)));
        command.Parameters.Add(new NpgsqlParameter("p2", framework.Code));
        command.Parameters.Add(new NpgsqlParameter("p3", framework.Name));
        command.Parameters.Add(new NpgsqlParameter("p4", framework.Description));
        command.Parameters.Add(new NpgsqlParameter("p5", framework.Version));
        command.Parameters.Add(new NpgsqlParameter("p6", framework.IsDefault));
        command.Parameters.Add(new NpgsqlParameter("p7", framework.IsActive));
        command.Parameters.Add(new NpgsqlParameter("p8", tenantId));
        command.Parameters.Add(new NpgsqlParameter("p9", actorId));
        command.Parameters.Add(new NpgsqlParameter("p10", nowText));
        command.Parameters.Add(new NpgsqlParameter("p11", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);
        framework.Id = newId;
        framework.TenantId = tenantId;
        framework.CreatedId = actorId;
        framework.CreatedDate = nowText;
        framework.UpdatedDate = nowText;
        framework.CreatedAt = nowText;
        framework.UpdatedAt = nowText;
        return framework;
    }

    public async Task<CompetencyFramework> UpdateCompetencyFrameworkAsync(CompetencyFramework framework, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(framework.TenantId);
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE competency_frameworks SET code = @p2, name = @p3, description = @p4, version = @p5,
                is_default = @p6, is_active = @p7, updated_id = @p8, updated_date = @p9, updated_at = @p9
            WHERE id = @p1 AND tenant_id = @p10 AND deleted_at IS NULL
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(framework.Id)));
        command.Parameters.Add(new NpgsqlParameter("p2", framework.Code));
        command.Parameters.Add(new NpgsqlParameter("p3", framework.Name));
        command.Parameters.Add(new NpgsqlParameter("p4", framework.Description));
        command.Parameters.Add(new NpgsqlParameter("p5", framework.Version));
        command.Parameters.Add(new NpgsqlParameter("p6", framework.IsDefault));
        command.Parameters.Add(new NpgsqlParameter("p7", framework.IsActive));
        command.Parameters.Add(new NpgsqlParameter("p8", actorId));
        command.Parameters.Add(new NpgsqlParameter("p9", nowText));
        command.Parameters.Add(new NpgsqlParameter("p10", tenantId));
        await command.ExecuteNonQueryAsync(cancellationToken);
        framework.UpdatedId = actorId;
        framework.UpdatedDate = nowText;
        framework.UpdatedAt = nowText;
        return framework;
    }

    public async Task SoftDeleteCompetencyFrameworkAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return;
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "UPDATE competency_frameworks SET deleted_at = @p1, updated_id = @p2, updated_date = @p3, updated_at = @p3 WHERE id = @p4 AND tenant_id = @p5";
        command.Parameters.Add(new NpgsqlParameter("p1", now));
        command.Parameters.Add(new NpgsqlParameter("p2", actorId));
        command.Parameters.Add(new NpgsqlParameter("p3", nowText));
        command.Parameters.Add(new NpgsqlParameter("p4", guid));
        command.Parameters.Add(new NpgsqlParameter("p5", TenantContext.TenantOrDefault(tenantId)));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    // ---------- Competencies ----------
    public async Task<List<Competency>> ListCompetenciesAsync(string tenantId, string? frameworkId = null, CancellationToken cancellationToken = default)
    {
        var competencies = new List<Competency>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        var sql = CompetencySelect + " WHERE tenant_id = @p1";
        var p = 1;
        command.Parameters.Add(new NpgsqlParameter($"p{p++}", TenantContext.TenantOrDefault(tenantId)));
        if (!string.IsNullOrEmpty(frameworkId)) { sql += $" AND framework_id = @p{p++}"; command.Parameters.Add(new NpgsqlParameter($"p{p - 1}", Guid.Parse(frameworkId))); }
        sql += " ORDER BY sort_order ASC, code ASC";
        command.CommandText = sql;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            competencies.Add(ReadCompetency(reader));
        return competencies;
    }

    public async Task<Competency?> GetCompetencyAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = CompetencySelect + " WHERE id = @p1 AND tenant_id = @p2";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadCompetency(reader) : null;
    }

    public async Task<Competency> CreateCompetencyAsync(Competency competency, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(competency.TenantId);
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        var newId = Guid.NewGuid().ToString();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO competencies (id, framework_id, parent_id, code, name, description, category, weight, level, sort_order, is_active, tenant_id, created_id, created_date)
            VALUES (@p1, @p2, @p3, @p4, @p5, @p6, @p7, @p8, @p9, @p10, @p11, @p12, @p13, @p14)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(newId)));
        command.Parameters.Add(new NpgsqlParameter("p2", Guid.Parse(competency.FrameworkId)));
        command.Parameters.Add(new NpgsqlParameter("p3", (object?)competency.ParentId is null ? DBNull.Value : Guid.Parse(competency.ParentId)));
        command.Parameters.Add(new NpgsqlParameter("p4", competency.Code));
        command.Parameters.Add(new NpgsqlParameter("p5", competency.Name));
        command.Parameters.Add(new NpgsqlParameter("p6", competency.Description));
        command.Parameters.Add(new NpgsqlParameter("p7", competency.Category));
        command.Parameters.Add(new NpgsqlParameter("p8", competency.Weight));
        command.Parameters.Add(new NpgsqlParameter("p9", competency.Level));
        command.Parameters.Add(new NpgsqlParameter("p10", competency.SortOrder));
        command.Parameters.Add(new NpgsqlParameter("p11", competency.IsActive));
        command.Parameters.Add(new NpgsqlParameter("p12", tenantId));
        command.Parameters.Add(new NpgsqlParameter("p13", actorId));
        command.Parameters.Add(new NpgsqlParameter("p14", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);
        competency.Id = newId;
        competency.TenantId = tenantId;
        competency.CreatedId = actorId;
        competency.CreatedDate = nowText;
        return competency;
    }

    // ---------- Competency levels ----------
    public async Task<List<CompetencyLevel>> ListCompetencyLevelsAsync(string tenantId, string? competencyId = null, CancellationToken cancellationToken = default)
    {
        var levels = new List<CompetencyLevel>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        var sql = CompetencyLevelSelect + " WHERE tenant_id = @p1";
        var p = 1;
        command.Parameters.Add(new NpgsqlParameter($"p{p++}", TenantContext.TenantOrDefault(tenantId)));
        if (!string.IsNullOrEmpty(competencyId)) { sql += $" AND competency_id = @p{p++}"; command.Parameters.Add(new NpgsqlParameter($"p{p - 1}", Guid.Parse(competencyId))); }
        sql += " ORDER BY competency_id, level";
        command.CommandText = sql;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            levels.Add(ReadCompetencyLevel(reader));
        return levels;
    }

    public async Task<CompetencyLevel?> GetCompetencyLevelAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = CompetencyLevelSelect + " WHERE id = @p1 AND tenant_id = @p2";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadCompetencyLevel(reader) : null;
    }

    public async Task<CompetencyLevel> CreateCompetencyLevelAsync(CompetencyLevel level, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(level.TenantId);
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        var newId = Guid.NewGuid().ToString();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO competency_levels (id, competency_id, level, label, description, behavioral_indicators, score_min, score_max, tenant_id, created_id, created_date)
            VALUES (@p1, @p2, @p3, @p4, @p5, @p6, @p7, @p8, @p9, @p10, @p11)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(newId)));
        command.Parameters.Add(new NpgsqlParameter("p2", Guid.Parse(level.CompetencyId)));
        command.Parameters.Add(new NpgsqlParameter("p3", level.Level));
        command.Parameters.Add(new NpgsqlParameter("p4", level.Label));
        command.Parameters.Add(new NpgsqlParameter("p5", level.Description));
        command.Parameters.Add(new NpgsqlParameter("p6", level.BehavioralIndicators));
        command.Parameters.Add(new NpgsqlParameter("p7", level.ScoreMin));
        command.Parameters.Add(new NpgsqlParameter("p8", level.ScoreMax));
        command.Parameters.Add(new NpgsqlParameter("p9", tenantId));
        command.Parameters.Add(new NpgsqlParameter("p10", actorId));
        command.Parameters.Add(new NpgsqlParameter("p11", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);
        level.Id = newId;
        level.TenantId = tenantId;
        level.CreatedId = actorId;
        level.CreatedDate = nowText;
        return level;
    }

    // ---------- Rating scales ----------
    public async Task<List<RatingScale>> ListRatingScalesAsync(string tenantId, bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        var scales = new List<RatingScale>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        var sql = RatingScaleSelect + " WHERE tenant_id = @p1 AND deleted_at IS NULL";
        if (!includeInactive) sql += " AND is_active = true";
        sql += " ORDER BY code ASC";
        command.CommandText = sql;
        command.Parameters.Add(new NpgsqlParameter("p1", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            scales.Add(ReadRatingScale(reader));
        return scales;
    }

    public async Task<RatingScale?> GetRatingScaleAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = RatingScaleSelect + " WHERE id = @p1 AND tenant_id = @p2 AND deleted_at IS NULL";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadRatingScale(reader) : null;
    }

    public async Task<RatingScale> CreateRatingScaleAsync(RatingScale scale, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(scale.TenantId);
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        var newId = Guid.NewGuid().ToString();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO rating_scales (id, code, name, description, min_score, max_score, is_default, tenant_id, created_id, created_date)
            VALUES (@p1, @p2, @p3, @p4, @p5, @p6, @p7, @p8, @p9, @p10)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(newId)));
        command.Parameters.Add(new NpgsqlParameter("p2", scale.Code));
        command.Parameters.Add(new NpgsqlParameter("p3", scale.Name));
        command.Parameters.Add(new NpgsqlParameter("p4", scale.Description));
        command.Parameters.Add(new NpgsqlParameter("p5", scale.MinScore));
        command.Parameters.Add(new NpgsqlParameter("p6", scale.MaxScore));
        command.Parameters.Add(new NpgsqlParameter("p7", scale.IsDefault));
        command.Parameters.Add(new NpgsqlParameter("p8", tenantId));
        command.Parameters.Add(new NpgsqlParameter("p9", actorId));
        command.Parameters.Add(new NpgsqlParameter("p10", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);
        scale.Id = newId;
        scale.TenantId = tenantId;
        scale.CreatedId = actorId;
        scale.CreatedDate = nowText;
        return scale;
    }

    public async Task<RatingScale> UpdateRatingScaleAsync(RatingScale scale, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(scale.TenantId);
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE rating_scales SET code = @p2, name = @p3, description = @p4, min_score = @p5,
                max_score = @p6, is_default = @p7 WHERE id = @p1 AND tenant_id = @p8
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(scale.Id)));
        command.Parameters.Add(new NpgsqlParameter("p2", scale.Code));
        command.Parameters.Add(new NpgsqlParameter("p3", scale.Name));
        command.Parameters.Add(new NpgsqlParameter("p4", scale.Description));
        command.Parameters.Add(new NpgsqlParameter("p5", scale.MinScore));
        command.Parameters.Add(new NpgsqlParameter("p6", scale.MaxScore));
        command.Parameters.Add(new NpgsqlParameter("p7", scale.IsDefault));
        command.Parameters.Add(new NpgsqlParameter("p8", tenantId));
        await command.ExecuteNonQueryAsync(cancellationToken);
        return scale;
    }

    // ---------- Rating scale levels ----------
    public async Task<List<RatingScaleLevel>> ListRatingScaleLevelsAsync(string tenantId, string? scaleId = null, CancellationToken cancellationToken = default)
    {
        var levels = new List<RatingScaleLevel>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        var sql = RatingScaleLevelSelect + " WHERE tenant_id = @p1";
        var p = 1;
        command.Parameters.Add(new NpgsqlParameter($"p{p++}", TenantContext.TenantOrDefault(tenantId)));
        if (!string.IsNullOrEmpty(scaleId)) { sql += $" AND scale_id = @p{p++}"; command.Parameters.Add(new NpgsqlParameter($"p{p - 1}", Guid.Parse(scaleId))); }
        sql += " ORDER BY scale_id, level";
        command.CommandText = sql;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            levels.Add(ReadRatingScaleLevel(reader));
        return levels;
    }

    public async Task<RatingScaleLevel?> GetRatingScaleLevelAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = RatingScaleLevelSelect + " WHERE id = @p1 AND tenant_id = @p2";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadRatingScaleLevel(reader) : null;
    }

    public async Task<RatingScaleLevel> CreateRatingScaleLevelAsync(RatingScaleLevel level, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(level.TenantId);
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        var newId = Guid.NewGuid().ToString();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO rating_scale_levels (id, scale_id, level, label, description, score_value, color, tenant_id, created_id, created_date)
            VALUES (@p1, @p2, @p3, @p4, @p5, @p6, @p7, @p8, @p9, @p10)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(newId)));
        command.Parameters.Add(new NpgsqlParameter("p2", Guid.Parse(level.ScaleId)));
        command.Parameters.Add(new NpgsqlParameter("p3", level.Level));
        command.Parameters.Add(new NpgsqlParameter("p4", level.Label));
        command.Parameters.Add(new NpgsqlParameter("p5", level.Description));
        command.Parameters.Add(new NpgsqlParameter("p6", level.ScoreValue));
        command.Parameters.Add(new NpgsqlParameter("p7", level.Color));
        command.Parameters.Add(new NpgsqlParameter("p8", tenantId));
        command.Parameters.Add(new NpgsqlParameter("p9", actorId));
        command.Parameters.Add(new NpgsqlParameter("p10", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);
        level.Id = newId;
        level.TenantId = tenantId;
        level.CreatedId = actorId;
        level.CreatedDate = nowText;
        return level;
    }

    // ---------- Appraisal templates ----------
    public async Task<List<AppraisalTemplate>> ListAppraisalTemplatesAsync(string tenantId, bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        var templates = new List<AppraisalTemplate>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        var sql = TemplateSelect + " WHERE tenant_id = @p1 AND deleted_at IS NULL";
        if (!includeInactive) sql += " AND is_active = true";
        sql += " ORDER BY code ASC";
        command.CommandText = sql;
        command.Parameters.Add(new NpgsqlParameter("p1", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            templates.Add(ReadAppraisalTemplate(reader));
        return templates;
    }

    public async Task<AppraisalTemplate?> GetAppraisalTemplateAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = TemplateSelect + " WHERE id = @p1 AND tenant_id = @p2 AND deleted_at IS NULL";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadAppraisalTemplate(reader) : null;
    }

    public async Task<AppraisalTemplate> CreateAppraisalTemplateAsync(AppraisalTemplate template, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(template.TenantId);
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        var newId = Guid.NewGuid().ToString();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO appraisal_templates (id, code, name, description, template_type, framework_id, scale_id, sections, is_default, is_active, tenant_id, created_id, created_date, updated_date, created_at, updated_at)
            VALUES (@p1, @p2, @p3, @p4, @p5, @p6, @p7, @p8, @p9, @p10, @p11, @p12, @p13, @p13, @p14, @p14)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(newId)));
        command.Parameters.Add(new NpgsqlParameter("p2", template.Code));
        command.Parameters.Add(new NpgsqlParameter("p3", template.Name));
        command.Parameters.Add(new NpgsqlParameter("p4", template.Description));
        command.Parameters.Add(new NpgsqlParameter("p5", template.TemplateType));
        command.Parameters.Add(new NpgsqlParameter("p6", (object?)template.FrameworkId is null ? DBNull.Value : Guid.Parse(template.FrameworkId)));
        command.Parameters.Add(new NpgsqlParameter("p7", (object?)template.ScaleId is null ? DBNull.Value : Guid.Parse(template.ScaleId)));
        command.Parameters.Add(new NpgsqlParameter("p8", template.SectionsJson));
        command.Parameters.Add(new NpgsqlParameter("p9", template.IsDefault));
        command.Parameters.Add(new NpgsqlParameter("p10", template.IsActive));
        command.Parameters.Add(new NpgsqlParameter("p11", tenantId));
        command.Parameters.Add(new NpgsqlParameter("p12", actorId));
        command.Parameters.Add(new NpgsqlParameter("p13", nowText));
        command.Parameters.Add(new NpgsqlParameter("p14", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);
        template.Id = newId;
        template.TenantId = tenantId;
        template.CreatedId = actorId;
        template.CreatedDate = nowText;
        template.UpdatedDate = nowText;
        template.CreatedAt = nowText;
        template.UpdatedAt = nowText;
        return template;
    }

    public async Task<AppraisalTemplate> UpdateAppraisalTemplateAsync(AppraisalTemplate template, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(template.TenantId);
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE appraisal_templates SET code = @p2, name = @p3, description = @p4, template_type = @p5,
                framework_id = @p6, scale_id = @p7, sections = @p8, is_default = @p9, is_active = @p10,
                updated_id = @p11, updated_date = @p12, updated_at = @p12
            WHERE id = @p1 AND tenant_id = @p13 AND deleted_at IS NULL
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(template.Id)));
        command.Parameters.Add(new NpgsqlParameter("p2", template.Code));
        command.Parameters.Add(new NpgsqlParameter("p3", template.Name));
        command.Parameters.Add(new NpgsqlParameter("p4", template.Description));
        command.Parameters.Add(new NpgsqlParameter("p5", template.TemplateType));
        command.Parameters.Add(new NpgsqlParameter("p6", (object?)template.FrameworkId is null ? DBNull.Value : Guid.Parse(template.FrameworkId)));
        command.Parameters.Add(new NpgsqlParameter("p7", (object?)template.ScaleId is null ? DBNull.Value : Guid.Parse(template.ScaleId)));
        command.Parameters.Add(new NpgsqlParameter("p8", template.SectionsJson));
        command.Parameters.Add(new NpgsqlParameter("p9", template.IsDefault));
        command.Parameters.Add(new NpgsqlParameter("p10", template.IsActive));
        command.Parameters.Add(new NpgsqlParameter("p11", actorId));
        command.Parameters.Add(new NpgsqlParameter("p12", nowText));
        command.Parameters.Add(new NpgsqlParameter("p13", tenantId));
        await command.ExecuteNonQueryAsync(cancellationToken);
        template.UpdatedId = actorId;
        template.UpdatedDate = nowText;
        template.UpdatedAt = nowText;
        return template;
    }

    public async Task SoftDeleteAppraisalTemplateAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return;
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "UPDATE appraisal_templates SET deleted_at = @p1, updated_id = @p2, updated_date = @p3, updated_at = @p3 WHERE id = @p4 AND tenant_id = @p5";
        command.Parameters.Add(new NpgsqlParameter("p1", now));
        command.Parameters.Add(new NpgsqlParameter("p2", actorId));
        command.Parameters.Add(new NpgsqlParameter("p3", nowText));
        command.Parameters.Add(new NpgsqlParameter("p4", guid));
        command.Parameters.Add(new NpgsqlParameter("p5", TenantContext.TenantOrDefault(tenantId)));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    // ---------- Appraisals ----------
    public async Task<List<Appraisal>> ListAppraisalsAsync(string tenantId, string? cycleId = null, string? employeeId = null, CancellationToken cancellationToken = default)
    {
        var appraisals = new List<Appraisal>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        var sql = AppraisalSelect + " WHERE tenant_id = @p1 AND deleted_at IS NULL";
        var p = 1;
        command.Parameters.Add(new NpgsqlParameter($"p{p++}", TenantContext.TenantOrDefault(tenantId)));
        if (!string.IsNullOrEmpty(cycleId)) { sql += $" AND cycle_id = @p{p++}"; command.Parameters.Add(new NpgsqlParameter($"p{p - 1}", Guid.Parse(cycleId))); }
        if (!string.IsNullOrEmpty(employeeId)) { sql += $" AND employee_id = @p{p++}"; command.Parameters.Add(new NpgsqlParameter($"p{p - 1}", employeeId)); }
        sql += " ORDER BY created_date DESC";
        command.CommandText = sql;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            appraisals.Add(ReadAppraisal(reader));
        return appraisals;
    }

    public async Task<Appraisal?> GetAppraisalAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = AppraisalSelect + " WHERE id = @p1 AND tenant_id = @p2 AND deleted_at IS NULL";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadAppraisal(reader) : null;
    }

    public async Task<Appraisal> CreateAppraisalAsync(Appraisal appraisal, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(appraisal.TenantId);
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        var newId = Guid.NewGuid().ToString();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO appraisals (id, cycle_id, employee_id, manager_id, template_id, status, self_score, manager_score, peer_score, final_score, overall_rating, strengths, improvement_areas, goals, tenant_id, created_id, created_date, updated_date, created_at, updated_at)
            VALUES (@p1, @p2, @p3, @p4, @p5, @p6, @p7, @p8, @p9, @p10, @p11, @p12, @p13, @p14, @p15, @p16, @p17, @p17, @p18, @p18)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(newId)));
        command.Parameters.Add(new NpgsqlParameter("p2", Guid.Parse(appraisal.CycleId)));
        command.Parameters.Add(new NpgsqlParameter("p3", appraisal.EmployeeId));
        command.Parameters.Add(new NpgsqlParameter("p4", (object?)appraisal.ManagerId is null ? DBNull.Value : appraisal.ManagerId));
        command.Parameters.Add(new NpgsqlParameter("p5", (object?)appraisal.TemplateId is null ? DBNull.Value : Guid.Parse(appraisal.TemplateId)));
        command.Parameters.Add(new NpgsqlParameter("p6", appraisal.Status));
        command.Parameters.Add(new NpgsqlParameter("p7", (object?)appraisal.SelfScore ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p8", (object?)appraisal.ManagerScore ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p9", (object?)appraisal.PeerScore ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p10", (object?)appraisal.FinalScore ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p11", appraisal.OverallRating ?? ""));
        command.Parameters.Add(new NpgsqlParameter("p12", appraisal.Strengths));
        command.Parameters.Add(new NpgsqlParameter("p13", appraisal.ImprovementAreas));
        command.Parameters.Add(new NpgsqlParameter("p14", appraisal.Goals));
        command.Parameters.Add(new NpgsqlParameter("p15", tenantId));
        command.Parameters.Add(new NpgsqlParameter("p16", actorId));
        command.Parameters.Add(new NpgsqlParameter("p17", nowText));
        command.Parameters.Add(new NpgsqlParameter("p18", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);
        appraisal.Id = newId;
        appraisal.TenantId = tenantId;
        appraisal.CreatedId = actorId;
        appraisal.CreatedDate = nowText;
        appraisal.UpdatedDate = nowText;
        appraisal.CreatedAt = nowText;
        appraisal.UpdatedAt = nowText;
        return appraisal;
    }

    public async Task<Appraisal> UpdateAppraisalAsync(Appraisal appraisal, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(appraisal.TenantId);
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE appraisals SET cycle_id = @p2, employee_id = @p3, manager_id = @p4, template_id = @p5,
                status = @p6, self_score = @p7, manager_score = @p8, peer_score = @p9, final_score = @p10,
                overall_rating = @p11, strengths = @p12, improvement_areas = @p13, goals = @p14,
                updated_id = @p15, updated_date = @p16, updated_at = @p16
            WHERE id = @p1 AND tenant_id = @p17 AND deleted_at IS NULL
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(appraisal.Id)));
        command.Parameters.Add(new NpgsqlParameter("p2", Guid.Parse(appraisal.CycleId)));
        command.Parameters.Add(new NpgsqlParameter("p3", appraisal.EmployeeId));
        command.Parameters.Add(new NpgsqlParameter("p4", (object?)appraisal.ManagerId is null ? DBNull.Value : appraisal.ManagerId));
        command.Parameters.Add(new NpgsqlParameter("p5", (object?)appraisal.TemplateId is null ? DBNull.Value : Guid.Parse(appraisal.TemplateId)));
        command.Parameters.Add(new NpgsqlParameter("p6", appraisal.Status));
        command.Parameters.Add(new NpgsqlParameter("p7", (object?)appraisal.SelfScore ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p8", (object?)appraisal.ManagerScore ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p9", (object?)appraisal.PeerScore ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p10", (object?)appraisal.FinalScore ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p11", appraisal.OverallRating ?? ""));
        command.Parameters.Add(new NpgsqlParameter("p12", appraisal.Strengths));
        command.Parameters.Add(new NpgsqlParameter("p13", appraisal.ImprovementAreas));
        command.Parameters.Add(new NpgsqlParameter("p14", appraisal.Goals));
        command.Parameters.Add(new NpgsqlParameter("p15", actorId));
        command.Parameters.Add(new NpgsqlParameter("p16", nowText));
        command.Parameters.Add(new NpgsqlParameter("p17", tenantId));
        await command.ExecuteNonQueryAsync(cancellationToken);
        appraisal.UpdatedId = actorId;
        appraisal.UpdatedDate = nowText;
        appraisal.UpdatedAt = nowText;
        return appraisal;
    }

    public async Task SoftDeleteAppraisalAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return;
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "UPDATE appraisals SET deleted_at = @p1, updated_id = @p2, updated_date = @p3, updated_at = @p3 WHERE id = @p4 AND tenant_id = @p5";
        command.Parameters.Add(new NpgsqlParameter("p1", now));
        command.Parameters.Add(new NpgsqlParameter("p2", actorId));
        command.Parameters.Add(new NpgsqlParameter("p3", nowText));
        command.Parameters.Add(new NpgsqlParameter("p4", guid));
        command.Parameters.Add(new NpgsqlParameter("p5", TenantContext.TenantOrDefault(tenantId)));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    // ---------- Appraisal feedback ----------
    public async Task<List<AppraisalFeedback>> ListAppraisalFeedbackAsync(string tenantId, string? appraisalId = null, CancellationToken cancellationToken = default)
    {
        var feedbacks = new List<AppraisalFeedback>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        var sql = FeedbackSelect + " WHERE tenant_id = @p1";
        var p = 1;
        command.Parameters.Add(new NpgsqlParameter($"p{p++}", TenantContext.TenantOrDefault(tenantId)));
        if (!string.IsNullOrEmpty(appraisalId)) { sql += $" AND appraisal_id = @p{p++}"; command.Parameters.Add(new NpgsqlParameter($"p{p - 1}", Guid.Parse(appraisalId))); }
        sql += " ORDER BY created_date ASC";
        command.CommandText = sql;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            feedbacks.Add(ReadAppraisalFeedback(reader));
        return feedbacks;
    }

    public async Task<AppraisalFeedback?> GetAppraisalFeedbackAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = FeedbackSelect + " WHERE id = @p1 AND tenant_id = @p2";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadAppraisalFeedback(reader) : null;
    }

    public async Task<AppraisalFeedback> CreateAppraisalFeedbackAsync(AppraisalFeedback feedback, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(feedback.TenantId);
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        var newId = Guid.NewGuid().ToString();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO appraisal_feedback (id, appraisal_id, reviewer_id, reviewer_type, relationship, competency_id, rating, comments, strengths, improvement_areas, status, submitted_at, tenant_id, created_id, created_date)
            VALUES (@p1, @p2, @p3, @p4, @p5, @p6, @p7, @p8, @p9, @p10, @p11, @p12, @p13, @p14, @p15)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(newId)));
        command.Parameters.Add(new NpgsqlParameter("p2", Guid.Parse(feedback.AppraisalId)));
        command.Parameters.Add(new NpgsqlParameter("p3", feedback.ReviewerId));
        command.Parameters.Add(new NpgsqlParameter("p4", feedback.ReviewerType));
        command.Parameters.Add(new NpgsqlParameter("p5", feedback.Relationship));
        command.Parameters.Add(new NpgsqlParameter("p6", (object?)feedback.CompetencyId is null ? DBNull.Value : Guid.Parse(feedback.CompetencyId)));
        command.Parameters.Add(new NpgsqlParameter("p7", (object?)feedback.Rating ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p8", feedback.Comments));
        command.Parameters.Add(new NpgsqlParameter("p9", feedback.Strengths));
        command.Parameters.Add(new NpgsqlParameter("p10", feedback.ImprovementAreas));
        command.Parameters.Add(new NpgsqlParameter("p11", feedback.Status));
        command.Parameters.Add(new NpgsqlParameter("p12", (object?)feedback.SubmittedAt ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p13", tenantId));
        command.Parameters.Add(new NpgsqlParameter("p14", actorId));
        command.Parameters.Add(new NpgsqlParameter("p15", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);
        feedback.Id = newId;
        feedback.TenantId = tenantId;
        feedback.CreatedId = actorId;
        feedback.CreatedDate = nowText;
        return feedback;
    }

    // ---------- Appraisal goals ----------
    public async Task<List<AppraisalGoal>> ListAppraisalGoalsAsync(string tenantId, string? appraisalId = null, CancellationToken cancellationToken = default)
    {
        var goals = new List<AppraisalGoal>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        var sql = GoalSelect + " WHERE tenant_id = @p1";
        var p = 1;
        command.Parameters.Add(new NpgsqlParameter($"p{p++}", TenantContext.TenantOrDefault(tenantId)));
        if (!string.IsNullOrEmpty(appraisalId)) { sql += $" AND appraisal_id = @p{p++}"; command.Parameters.Add(new NpgsqlParameter($"p{p - 1}", Guid.Parse(appraisalId))); }
        sql += " ORDER BY created_date ASC";
        command.CommandText = sql;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            goals.Add(ReadAppraisalGoal(reader));
        return goals;
    }

    public async Task<AppraisalGoal?> GetAppraisalGoalAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = GoalSelect + " WHERE id = @p1 AND tenant_id = @p2";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadAppraisalGoal(reader) : null;
    }

    public async Task<AppraisalGoal> CreateAppraisalGoalAsync(AppraisalGoal goal, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(goal.TenantId);
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        var newId = Guid.NewGuid().ToString();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO appraisal_goals (id, appraisal_id, title, description, goal_type, target_date, status, progress, tenant_id, created_id, created_date)
            VALUES (@p1, @p2, @p3, @p4, @p5, @p6, @p7, @p8, @p9, @p10, @p11)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(newId)));
        command.Parameters.Add(new NpgsqlParameter("p2", Guid.Parse(goal.AppraisalId)));
        command.Parameters.Add(new NpgsqlParameter("p3", goal.Title));
        command.Parameters.Add(new NpgsqlParameter("p4", goal.Description));
        command.Parameters.Add(new NpgsqlParameter("p5", goal.GoalType));
        command.Parameters.Add(new NpgsqlParameter("p6", goal.TargetDate is null ? (object)DBNull.Value : (object)DateTime.Parse(goal.TargetDate)));
        command.Parameters.Add(new NpgsqlParameter("p7", goal.Status));
        command.Parameters.Add(new NpgsqlParameter("p8", goal.Progress));
        command.Parameters.Add(new NpgsqlParameter("p9", tenantId));
        command.Parameters.Add(new NpgsqlParameter("p10", actorId));
        command.Parameters.Add(new NpgsqlParameter("p11", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);
        goal.Id = newId;
        goal.TenantId = tenantId;
        goal.CreatedId = actorId;
        goal.CreatedDate = nowText;
        return goal;
    }

    // ---------- Calibration sessions ----------
    public async Task<List<CalibrationSession>> ListCalibrationSessionsAsync(string tenantId, string? cycleId = null, CancellationToken cancellationToken = default)
    {
        var sessions = new List<CalibrationSession>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        var sql = CalibrationSelect + " WHERE tenant_id = @p1";
        var p = 1;
        command.Parameters.Add(new NpgsqlParameter($"p{p++}", TenantContext.TenantOrDefault(tenantId)));
        if (!string.IsNullOrEmpty(cycleId)) { sql += $" AND cycle_id = @p{p++}"; command.Parameters.Add(new NpgsqlParameter($"p{p - 1}", Guid.Parse(cycleId))); }
        sql += " ORDER BY created_date ASC";
        command.CommandText = sql;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            sessions.Add(ReadCalibrationSession(reader));
        return sessions;
    }

    public async Task<CalibrationSession?> GetCalibrationSessionAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = CalibrationSelect + " WHERE id = @p1 AND tenant_id = @p2";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadCalibrationSession(reader) : null;
    }

    public async Task<CalibrationSession> CreateCalibrationSessionAsync(CalibrationSession session, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(session.TenantId);
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        var newId = Guid.NewGuid().ToString();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO calibration_sessions (id, cycle_id, name, description, facilitator_id, participants, status, tenant_id, created_id, created_date)
            VALUES (@p1, @p2, @p3, @p4, @p5, @p6, @p7, @p8, @p9, @p10)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(newId)));
        command.Parameters.Add(new NpgsqlParameter("p2", Guid.Parse(session.CycleId)));
        command.Parameters.Add(new NpgsqlParameter("p3", session.Name));
        command.Parameters.Add(new NpgsqlParameter("p4", session.Description));
        command.Parameters.Add(new NpgsqlParameter("p5", session.FacilitatorId));
        command.Parameters.Add(new NpgsqlParameter("p6", session.ParticipantsJson));
        command.Parameters.Add(new NpgsqlParameter("p7", session.Status));
        command.Parameters.Add(new NpgsqlParameter("p8", tenantId));
        command.Parameters.Add(new NpgsqlParameter("p9", actorId));
        command.Parameters.Add(new NpgsqlParameter("p10", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);
        session.Id = newId;
        session.TenantId = tenantId;
        session.CreatedId = actorId;
        session.CreatedDate = nowText;
        return session;
    }

    // ---------- Readers ----------
    private static AppraisalCycle ReadAppraisalCycle(NpgsqlDataReader reader)
    {
        return new AppraisalCycle
        {
            Id = reader.GetGuid(0).ToString(),
            Code = reader.GetString(1),
            Name = reader.GetString(2),
            Description = reader.GetString(3),
            CycleType = reader.GetString(4),
            StartDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(5)),
            EndDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(6)),
            SelfAssessmentStart = reader.IsDBNull(7) ? null : TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(7)),
            SelfAssessmentEnd = reader.IsDBNull(8) ? null : TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(8)),
            ManagerReviewStart = reader.IsDBNull(9) ? null : TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(9)),
            ManagerReviewEnd = reader.IsDBNull(10) ? null : TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(10)),
            PeerReviewStart = reader.IsDBNull(11) ? null : TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(11)),
            PeerReviewEnd = reader.IsDBNull(12) ? null : TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(12)),
            CalibrationStart = reader.IsDBNull(13) ? null : TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(13)),
            CalibrationEnd = reader.IsDBNull(14) ? null : TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(14)),
            Status = reader.GetString(15),
            IsActive = reader.GetBoolean(16),
            TenantId = reader.GetString(17),
            CreatedId = reader.GetString(18),
            UpdatedId = reader.GetString(19),
            CreatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(20)),
            UpdatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(21)),
            CreatedAt = reader.GetString(22),
            UpdatedAt = reader.GetString(23),
            DeletedAt = reader.IsDBNull(24) ? null : TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(24))
        };
    }

    private static CompetencyFramework ReadCompetencyFramework(NpgsqlDataReader reader)
    {
        return new CompetencyFramework
        {
            Id = reader.GetGuid(0).ToString(),
            Code = reader.GetString(1),
            Name = reader.GetString(2),
            Description = reader.GetString(3),
            Version = reader.GetString(4),
            IsDefault = reader.GetBoolean(5),
            IsActive = reader.GetBoolean(6),
            TenantId = reader.GetString(7),
            CreatedId = reader.GetString(8),
            UpdatedId = reader.GetString(9),
            CreatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(10)),
            UpdatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(11)),
            CreatedAt = reader.GetString(12),
            UpdatedAt = reader.GetString(13),
            DeletedAt = reader.IsDBNull(14) ? null : TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(14))
        };
    }

    private static Competency ReadCompetency(NpgsqlDataReader reader)
    {
        return new Competency
        {
            Id = reader.GetGuid(0).ToString(),
            FrameworkId = reader.GetGuid(1).ToString(),
            ParentId = reader.IsDBNull(2) ? null : reader.GetGuid(2).ToString(),
            Code = reader.GetString(3),
            Name = reader.GetString(4),
            Description = reader.GetString(5),
            Category = reader.GetString(6),
            Weight = reader.GetDecimal(7),
            Level = reader.GetInt32(8),
            SortOrder = reader.GetInt32(9),
            IsActive = reader.GetBoolean(10),
            TenantId = reader.GetString(11),
            CreatedId = reader.GetString(12),
            CreatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(13))
        };
    }

    private static CompetencyLevel ReadCompetencyLevel(NpgsqlDataReader reader)
    {
        return new CompetencyLevel
        {
            Id = reader.GetGuid(0).ToString(),
            CompetencyId = reader.GetGuid(1).ToString(),
            Level = reader.GetInt32(2),
            Label = reader.GetString(3),
            Description = reader.GetString(4),
            BehavioralIndicators = reader.GetString(5),
            ScoreMin = reader.GetDecimal(6),
            ScoreMax = reader.GetDecimal(7),
            TenantId = reader.GetString(8),
            CreatedId = reader.GetString(9),
            CreatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(10))
        };
    }

    private static RatingScale ReadRatingScale(NpgsqlDataReader reader)
    {
        return new RatingScale
        {
            Id = reader.GetGuid(0).ToString(),
            Code = reader.GetString(1),
            Name = reader.GetString(2),
            Description = reader.GetString(3),
            MinScore = reader.GetDecimal(4),
            MaxScore = reader.GetDecimal(5),
            IsDefault = reader.GetBoolean(6),
            TenantId = reader.GetString(7),
            CreatedId = reader.GetString(8),
            CreatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(9))
        };
    }

    private static RatingScaleLevel ReadRatingScaleLevel(NpgsqlDataReader reader)
    {
        return new RatingScaleLevel
        {
            Id = reader.GetGuid(0).ToString(),
            ScaleId = reader.GetGuid(1).ToString(),
            Level = reader.GetInt32(2),
            Label = reader.GetString(3),
            Description = reader.GetString(4),
            ScoreValue = reader.GetDecimal(5),
            Color = reader.GetString(6),
            TenantId = reader.GetString(7),
            CreatedId = reader.GetString(8),
            CreatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(9))
        };
    }

    private static AppraisalTemplate ReadAppraisalTemplate(NpgsqlDataReader reader)
    {
        return new AppraisalTemplate
        {
            Id = reader.GetGuid(0).ToString(),
            Code = reader.GetString(1),
            Name = reader.GetString(2),
            Description = reader.GetString(3),
            TemplateType = reader.GetString(4),
            FrameworkId = reader.IsDBNull(5) ? null : reader.GetGuid(5).ToString(),
            ScaleId = reader.IsDBNull(6) ? null : reader.GetGuid(6).ToString(),
            SectionsJson = reader.GetString(7) ?? "[]",
            IsDefault = reader.GetBoolean(8),
            IsActive = reader.GetBoolean(9),
            TenantId = reader.GetString(10),
            CreatedId = reader.GetString(11),
            UpdatedId = reader.GetString(12),
            CreatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(13)),
            UpdatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(14)),
            CreatedAt = reader.GetString(15),
            UpdatedAt = reader.GetString(16),
            DeletedAt = reader.IsDBNull(17) ? null : TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(17))
        };
    }

    private static Appraisal ReadAppraisal(NpgsqlDataReader reader)
    {
        return new Appraisal
        {
            Id = reader.GetGuid(0).ToString(),
            CycleId = reader.GetGuid(1).ToString(),
            EmployeeId = reader.GetString(2),
            ManagerId = reader.IsDBNull(3) ? null : reader.GetString(3),
            TemplateId = reader.IsDBNull(4) ? null : reader.GetGuid(4).ToString(),
            Status = reader.GetString(5),
            SelfScore = reader.IsDBNull(6) ? null : reader.GetDecimal(6),
            ManagerScore = reader.IsDBNull(7) ? null : reader.GetDecimal(7),
            PeerScore = reader.IsDBNull(8) ? null : reader.GetDecimal(8),
            FinalScore = reader.IsDBNull(9) ? null : reader.GetDecimal(9),
            OverallRating = reader.IsDBNull(10) ? null : reader.GetString(10),
            Strengths = reader.GetString(11),
            ImprovementAreas = reader.GetString(12),
            Goals = reader.GetString(13),
            TenantId = reader.GetString(14),
            CreatedId = reader.GetString(15),
            UpdatedId = reader.GetString(16),
            CreatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(17)),
            UpdatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(18)),
            CreatedAt = reader.GetString(19),
            UpdatedAt = reader.GetString(20),
            DeletedAt = reader.IsDBNull(21) ? null : TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(21))
        };
    }

    private static AppraisalFeedback ReadAppraisalFeedback(NpgsqlDataReader reader)
    {
        return new AppraisalFeedback
        {
            Id = reader.GetGuid(0).ToString(),
            AppraisalId = reader.GetGuid(1).ToString(),
            ReviewerId = reader.GetString(2),
            ReviewerType = reader.GetString(3),
            Relationship = reader.GetString(4),
            CompetencyId = reader.IsDBNull(5) ? null : reader.GetGuid(5).ToString(),
            Rating = reader.IsDBNull(6) ? null : reader.GetDecimal(6),
            Comments = reader.GetString(7),
            Strengths = reader.GetString(8),
            ImprovementAreas = reader.GetString(9),
            Status = reader.GetString(10),
            SubmittedAt = reader.IsDBNull(11) ? null : TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(11)),
            TenantId = reader.GetString(12),
            CreatedId = reader.GetString(13),
            CreatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(14))
        };
    }

    private static AppraisalGoal ReadAppraisalGoal(NpgsqlDataReader reader)
    {
        return new AppraisalGoal
        {
            Id = reader.GetGuid(0).ToString(),
            AppraisalId = reader.GetGuid(1).ToString(),
            Title = reader.GetString(2),
            Description = reader.GetString(3),
            GoalType = reader.GetString(4),
            TargetDate = reader.IsDBNull(5) ? null : reader.GetDateTime(5).ToString(),
            Status = reader.GetString(6),
            Progress = reader.GetDecimal(7),
            TenantId = reader.GetString(8),
            CreatedId = reader.GetString(9),
            CreatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(10))
        };
    }

    private static CalibrationSession ReadCalibrationSession(NpgsqlDataReader reader)
    {
        return new CalibrationSession
        {
            Id = reader.GetGuid(0).ToString(),
            CycleId = reader.GetGuid(1).ToString(),
            Name = reader.GetString(2),
            Description = reader.GetString(3),
            FacilitatorId = reader.GetString(4),
            ParticipantsJson = reader.GetString(5) ?? "[]",
            Status = reader.GetString(6),
            ScheduledAt = reader.IsDBNull(7) ? null : TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(7)),
            CompletedAt = reader.IsDBNull(8) ? null : TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(8)),
            TenantId = reader.GetString(9),
            CreatedId = reader.GetString(10),
            CreatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(11))
        };
    }
}
