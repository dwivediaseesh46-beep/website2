using Npgsql;
using Savior.BuildingBlocks.Common;
using Savior.Infrastructure.Persistence;
using Savior.Modules.Recruitment.Domain;

namespace Savior.Modules.Recruitment.Data;

public interface IPositionStore
{
    Task<List<Position>> ListAsync(string tenantId, CancellationToken cancellationToken = default);
    Task<Position?> GetByIdAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<Position> CreateAsync(Position position, string actorId, string actorName, CancellationToken cancellationToken = default);
    Task<Position?> UpdateAsync(Position position, string actorId, CancellationToken cancellationToken = default);
    Task SoftDeleteAsync(string id, string actorId, CancellationToken cancellationToken = default);
}

public interface IPositionRequisitionStore
{
    Task<List<PositionRequisition>> ListAsync(string tenantId, string? status, string? requisitionType, string? search, CancellationToken cancellationToken = default);
    Task<PositionRequisition?> GetByIdAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<PositionRequisition> CreateAsync(PositionRequisition requisition, string actorId, string actorName, CancellationToken cancellationToken = default);
    Task<PositionRequisition?> UpdateAsync(PositionRequisition requisition, string actorId, CancellationToken cancellationToken = default);
    Task UpdateStatusAsync(string id, string status, string actorId, CancellationToken cancellationToken = default);
    Task SoftDeleteAsync(string id, string actorId, CancellationToken cancellationToken = default);
}

public sealed class PositionRequisitionRepository : IPositionStore, IPositionRequisitionStore
{
    private const string PositionColumns = """
        id, code, title, department, location, job_grade, job_band, employment_type, headcount_approved,
        headcount_filled, cost_center, budget_code, salary_min, salary_max, currency, is_backfill,
        replaced_position_id, reports_to_position_id, status, COALESCE(created_id, ''), COALESCE(updated_id, ''),
        created_at, updated_at
        """;

    private const string RequisitionColumns = """
        id, requisition_no, position_id, title, department, location, job_grade, job_band, employment_type,
        headcount_requested, requisition_type, cost_center, budget_code, salary_min, salary_max, currency,
        justification, jd_template_id, jd_snapshot, status, submitted_by, submitted_by_name, submitted_at,
        approved_by, approved_at, COALESCE(created_id, ''), COALESCE(updated_id, ''), created_at, updated_at
        """;

    private readonly IDatabaseConnectionFactory _factory;

    public PositionRequisitionRepository(IDatabaseConnectionFactory factory) => _factory = factory;

    // ---------- Positions ----------
    public async Task<List<Position>> ListAsync(string tenantId, CancellationToken cancellationToken = default)
    {
        var posts = new List<Position>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {PositionColumns} FROM positions WHERE tenant_id = @p1 AND deleted_at IS NULL ORDER BY created_at DESC";
        command.Parameters.Add(new NpgsqlParameter("p1", tenantId));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            posts.Add(ReadPosition(reader));
        return posts;
    }

    public async Task<Position?> GetPositionByIdAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {PositionColumns} FROM positions WHERE id = @p1 AND tenant_id = @p2 AND deleted_at IS NULL";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", tenantId));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadPosition(reader) : null;
    }

    public async Task<Position> CreateAsync(Position position, string actorId, string actorName, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        position.Id = Guid.NewGuid().ToString();
        position.CreatedAt = nowText;
        position.UpdatedAt = nowText;

        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO positions (id, code, title, department, location, job_grade, job_band, employment_type,
                headcount_approved, headcount_filled, cost_center, budget_code, salary_min, salary_max, currency,
                is_backfill, replaced_position_id, reports_to_position_id, status, created_id, updated_id,
                created_date, updated_date, created_at, updated_at)
            VALUES ($1,$2,$3,$4,$5,$6,$7,$8,$9,$10,$11,$12,$13,$14,$15,$16,$17,$18,$19,$20,$21,$22,$23,$23,$24,$24,$25,$25)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(position.Id)));
        command.Parameters.Add(new NpgsqlParameter("p2", position.Code));
        command.Parameters.Add(new NpgsqlParameter("p3", position.Title));
        command.Parameters.Add(new NpgsqlParameter("p4", position.Department));
        command.Parameters.Add(new NpgsqlParameter("p5", position.Location));
        command.Parameters.Add(new NpgsqlParameter("p6", position.JobGrade));
        command.Parameters.Add(new NpgsqlParameter("p7", position.JobBand));
        command.Parameters.Add(new NpgsqlParameter("p8", position.EmploymentType));
        command.Parameters.Add(new NpgsqlParameter("p9", position.HeadcountApproved));
        command.Parameters.Add(new NpgsqlParameter("p10", position.HeadcountFilled));
        command.Parameters.Add(new NpgsqlParameter("p11", position.CostCenter));
        command.Parameters.Add(new NpgsqlParameter("p12", position.BudgetCode));
        command.Parameters.Add(new NpgsqlParameter("p13", position.SalaryMin.HasValue ? (object)position.SalaryMin.Value : DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p14", position.SalaryMax.HasValue ? (object)position.SalaryMax.Value : DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p15", position.Currency));
        command.Parameters.Add(new NpgsqlParameter("p16", position.IsBackfill));
        command.Parameters.Add(new NpgsqlParameter("p17", string.IsNullOrEmpty(position.ReplacedPositionId) ? null : Guid.Parse(position.ReplacedPositionId)));
        command.Parameters.Add(new NpgsqlParameter("p18", string.IsNullOrEmpty(position.ReportsToPositionId) ? null : Guid.Parse(position.ReportsToPositionId)));
        command.Parameters.Add(new NpgsqlParameter("p19", position.Status));
        command.Parameters.Add(new NpgsqlParameter("p20", actorId));
        command.Parameters.Add(new NpgsqlParameter("p21", actorId));
        command.Parameters.Add(new NpgsqlParameter("p22", now));
        command.Parameters.Add(new NpgsqlParameter("p23", nowText));
        command.Parameters.Add(new NpgsqlParameter("p24", actorId));
        command.Parameters.Add(new NpgsqlParameter("p25", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);
        return position;
    }

    public async Task<Position?> UpdateAsync(Position position, string actorId, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE positions SET title = $2, department = $3, location = $4, job_grade = $5, job_band = $6,
                employment_type = $7, headcount_approved = $8, headcount_filled = $9, cost_center = $10,
                budget_code = $11, salary_min = $12, salary_max = $13, currency = $14, is_backfill = $15,
                replaced_position_id = $16, reports_to_position_id = $17, status = $18, updated_id = $19,
                updated_date = $20, updated_at = $21
            WHERE id = $1 AND tenant_id = $22 AND deleted_at IS NULL
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(position.Id)));
        command.Parameters.Add(new NpgsqlParameter("p2", position.Title));
        command.Parameters.Add(new NpgsqlParameter("p3", position.Department));
        command.Parameters.Add(new NpgsqlParameter("p4", position.Location));
        command.Parameters.Add(new NpgsqlParameter("p5", position.JobGrade));
        command.Parameters.Add(new NpgsqlParameter("p6", position.JobBand));
        command.Parameters.Add(new NpgsqlParameter("p7", position.EmploymentType));
        command.Parameters.Add(new NpgsqlParameter("p8", position.HeadcountApproved));
        command.Parameters.Add(new NpgsqlParameter("p9", position.HeadcountFilled));
        command.Parameters.Add(new NpgsqlParameter("p10", position.CostCenter));
        command.Parameters.Add(new NpgsqlParameter("p11", position.BudgetCode));
        command.Parameters.Add(new NpgsqlParameter("p12", position.SalaryMin.HasValue ? (object)position.SalaryMin.Value : DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p13", position.SalaryMax.HasValue ? (object)position.SalaryMax.Value : DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p14", position.Currency));
        command.Parameters.Add(new NpgsqlParameter("p15", position.IsBackfill));
        command.Parameters.Add(new NpgsqlParameter("p16", string.IsNullOrEmpty(position.ReplacedPositionId) ? null : Guid.Parse(position.ReplacedPositionId)));
        command.Parameters.Add(new NpgsqlParameter("p17", string.IsNullOrEmpty(position.ReportsToPositionId) ? null : Guid.Parse(position.ReportsToPositionId)));
        command.Parameters.Add(new NpgsqlParameter("p18", position.Status));
        command.Parameters.Add(new NpgsqlParameter("p19", actorId));
        command.Parameters.Add(new NpgsqlParameter("p20", now));
        command.Parameters.Add(new NpgsqlParameter("p21", nowText));
        command.Parameters.Add(new NpgsqlParameter("p22", position.TenantId));
        var rows = await command.ExecuteNonQueryAsync(cancellationToken);
        return rows == 0 ? null : await GetPositionByIdAsync(position.Id, position.TenantId, cancellationToken);
    }

    public async Task SoftDeletePositionAsync(string id, string actorId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "UPDATE positions SET deleted_at = now(), updated_id = @p2, updated_date = now(), updated_at = @p3 WHERE id = @p1 AND deleted_at IS NULL";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", actorId));
        command.Parameters.Add(new NpgsqlParameter("p3", TimeFmt.NowRfc3339()));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    // ---------- Position requisitions ----------
    public async Task<List<PositionRequisition>> ListAsync(string tenantId, string? status, string? requisitionType, string? search, CancellationToken cancellationToken = default)
    {
        var where = new List<string> { "tenant_id = @p1", "deleted_at IS NULL" };
        var parameters = new List<NpgsqlParameter> { new("p1", tenantId) };
        var idx = 2;
        if (!string.IsNullOrWhiteSpace(status)) { where.Add($"status = @p{idx}"); parameters.Add(new NpgsqlParameter("p" + idx++, status.Trim().ToLowerInvariant())); }
        if (!string.IsNullOrWhiteSpace(requisitionType)) { where.Add($"requisition_type = @p{idx}"); parameters.Add(new NpgsqlParameter("p" + idx++, requisitionType.Trim().ToLowerInvariant())); }
        if (!string.IsNullOrWhiteSpace(search))
        {
            var like = "%" + search.Trim().ToLowerInvariant() + "%";
            where.Add($"(lower(requisition_no) LIKE @p{idx} OR lower(title) LIKE @p{idx} OR lower(department) LIKE @p{idx} OR lower(cost_center) LIKE @p{idx})");
            parameters.Add(new NpgsqlParameter("p" + idx++, like));
        }

        var requisitions = new List<PositionRequisition>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {RequisitionColumns} FROM position_requisitions WHERE {string.Join(" AND ", where)} ORDER BY created_at DESC";
        foreach (var parameter in parameters) command.Parameters.Add(parameter);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            requisitions.Add(ReadRequisition(reader));
        return requisitions;
    }

    public async Task<PositionRequisition?> GetByIdAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {RequisitionColumns} FROM position_requisitions WHERE id = @p1 AND tenant_id = @p2 AND deleted_at IS NULL";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", tenantId));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadRequisition(reader) : null;
    }

    public async Task<PositionRequisition> CreateAsync(PositionRequisition requisition, string actorId, string actorName, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        requisition.Id = Guid.NewGuid().ToString();
        requisition.SubmittedBy = actorId;
        requisition.SubmittedByName = actorName;
        requisition.CreatedAt = nowText;
        requisition.UpdatedAt = nowText;

        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO position_requisitions (id, requisition_no, position_id, title, department, location, job_grade, job_band, employment_type,
                headcount_requested, requisition_type, cost_center, budget_code, salary_min, salary_max, currency,
                justification, jd_template_id, jd_snapshot, status, submitted_by, submitted_by_name, submitted_at,
                approved_by, approved_at, created_id, updated_id, created_at, updated_at)
            VALUES (@p1,@p2,@p3,@p4,@p5,@p6,@p7,@p8,@p9,@p10,@p11,@p12,@p13,@p14,@p15,@p16,@p17,@p18,@p19,@p20,@p21,@p22,@p23,@p24,@p25,@p26,@p26,@p27,@p27)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(requisition.Id)));
        command.Parameters.Add(new NpgsqlParameter("p2", requisition.RequisitionNo));
        command.Parameters.Add(new NpgsqlParameter("p3", (object?)requisition.PositionId is null ? DBNull.Value : Guid.Parse(requisition.PositionId)));
        command.Parameters.Add(new NpgsqlParameter("p4", requisition.Title));
        command.Parameters.Add(new NpgsqlParameter("p5", requisition.Department));
        command.Parameters.Add(new NpgsqlParameter("p6", requisition.Location));
        command.Parameters.Add(new NpgsqlParameter("p7", requisition.JobGrade));
        command.Parameters.Add(new NpgsqlParameter("p8", requisition.JobBand));
        command.Parameters.Add(new NpgsqlParameter("p9", requisition.EmploymentType));
        command.Parameters.Add(new NpgsqlParameter("p10", requisition.HeadcountRequested));
        command.Parameters.Add(new NpgsqlParameter("p11", requisition.RequisitionType));
        command.Parameters.Add(new NpgsqlParameter("p12", requisition.CostCenter));
        command.Parameters.Add(new NpgsqlParameter("p13", requisition.BudgetCode));
        command.Parameters.Add(new NpgsqlParameter("p14", (object?)requisition.SalaryMin ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p15", (object?)requisition.SalaryMax ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p16", requisition.Currency));
        command.Parameters.Add(new NpgsqlParameter("p17", requisition.Justification));
        command.Parameters.Add(new NpgsqlParameter("p18", (object?)requisition.JdTemplateId is null ? DBNull.Value : Guid.Parse(requisition.JdTemplateId)));
        command.Parameters.Add(new NpgsqlParameter("p19", requisition.JdSnapshot));
        command.Parameters.Add(new NpgsqlParameter("p20", requisition.Status));
        command.Parameters.Add(new NpgsqlParameter("p21", requisition.SubmittedBy));
        command.Parameters.Add(new NpgsqlParameter("p22", requisition.SubmittedByName));
        command.Parameters.Add(new NpgsqlParameter("p23", (object?)requisition.SubmittedAt ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p24", requisition.ApprovedBy));
        command.Parameters.Add(new NpgsqlParameter("p25", (object?)requisition.ApprovedAt ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p26", actorId));
        command.Parameters.Add(new NpgsqlParameter("p27", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);
        return requisition;
    }

    public async Task<PositionRequisition?> UpdateAsync(PositionRequisition requisition, string actorId, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        var tenantId = requisition.TenantId;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE position_requisitions SET requisition_no = @p2, title = @p3, department = @p4, location = @p5,
                job_grade = @p6, job_band = @p7, employment_type = @p8, headcount_requested = @p9,
                requisition_type = @p10, cost_center = @p11, budget_code = @p12, salary_min = @p13,
                salary_max = @p14, currency = @p15, justification = @p16, jd_snapshot = @p19,
                status = @p20, submitted_by = @p21, submitted_by_name = @p22, submitted_at = @p23,
                approved_by = @p24, approved_at = @p25, updated_id = @p26, updated_date = @p27, updated_at = @p27
            WHERE id = @p1 AND tenant_id = @p28 AND deleted_at IS NULL
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(requisition.Id)));
        command.Parameters.Add(new NpgsqlParameter("p2", requisition.RequisitionNo));
        command.Parameters.Add(new NpgsqlParameter("p3", requisition.Title));
        command.Parameters.Add(new NpgsqlParameter("p4", requisition.Department));
        command.Parameters.Add(new NpgsqlParameter("p5", requisition.Location));
        command.Parameters.Add(new NpgsqlParameter("p6", requisition.JobGrade));
        command.Parameters.Add(new NpgsqlParameter("p7", requisition.JobBand));
        command.Parameters.Add(new NpgsqlParameter("p8", requisition.EmploymentType));
        command.Parameters.Add(new NpgsqlParameter("p9", requisition.HeadcountRequested));
        command.Parameters.Add(new NpgsqlParameter("p10", requisition.RequisitionType));
        command.Parameters.Add(new NpgsqlParameter("p11", requisition.CostCenter));
        command.Parameters.Add(new NpgsqlParameter("p12", requisition.BudgetCode));
        command.Parameters.Add(new NpgsqlParameter("p13", (object?)requisition.SalaryMin ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p14", (object?)requisition.SalaryMax ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p15", requisition.Currency));
        command.Parameters.Add(new NpgsqlParameter("p16", requisition.Justification));
        command.Parameters.Add(new NpgsqlParameter("p19", requisition.JdSnapshot));
        command.Parameters.Add(new NpgsqlParameter("p20", requisition.Status));
        command.Parameters.Add(new NpgsqlParameter("p21", requisition.SubmittedBy));
        command.Parameters.Add(new NpgsqlParameter("p22", requisition.SubmittedByName));
        command.Parameters.Add(new NpgsqlParameter("p23", (object?)requisition.SubmittedAt ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p24", requisition.ApprovedBy));
        command.Parameters.Add(new NpgsqlParameter("p25", (object?)requisition.ApprovedAt ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p26", actorId));
        command.Parameters.Add(new NpgsqlParameter("p27", nowText));
        command.Parameters.Add(new NpgsqlParameter("p28", tenantId));
        var rows = await command.ExecuteNonQueryAsync(cancellationToken);
        return rows == 0 ? null : await GetByIdAsync(requisition.Id, tenantId, cancellationToken);
    }

    public async Task UpdateStatusAsync(string id, string status, string actorId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "UPDATE position_requisitions SET status = @p2 WHERE id = @p1";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", status));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task SoftDeleteAsync(string id, string actorId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "UPDATE position_requisitions SET deleted_at = now(), updated_id = @p2 WHERE id = @p1";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", actorId));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    // ---------- Readers ----------
    public static Position ReadPosition(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0).ToString(),
        Code = reader.GetString(1),
        Title = reader.GetString(2),
        Department = reader.GetString(3),
        Location = reader.GetString(4),
        JobGrade = reader.GetString(5),
        JobBand = reader.GetString(6),
        EmploymentType = reader.GetString(7),
        HeadcountApproved = reader.GetInt32(8),
        HeadcountFilled = reader.GetInt32(9),
        CostCenter = reader.GetString(10),
        BudgetCode = reader.GetString(11),
        SalaryMin = reader.IsDBNull(12) ? null : reader.GetDecimal(12),
        SalaryMax = reader.IsDBNull(13) ? null : reader.GetDecimal(13),
        Currency = reader.GetString(14),
        IsBackfill = reader.GetBoolean(15),
        ReplacedPositionId = reader.IsDBNull(16) ? null : reader.GetGuid(16).ToString(),
        ReportsToPositionId = reader.IsDBNull(17) ? null : reader.GetGuid(17).ToString(),
        Status = reader.GetString(18),
        CreatedAt = reader.GetString(21),
        UpdatedAt = reader.GetString(22)
    };

    public static PositionRequisition ReadRequisition(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0).ToString(),
        RequisitionNo = reader.GetString(1),
        PositionId = reader.IsDBNull(2) ? null : reader.GetGuid(2).ToString(),
        Title = reader.GetString(3),
        Department = reader.GetString(4),
        Location = reader.GetString(5),
        JobGrade = reader.GetString(6),
        JobBand = reader.GetString(7),
        EmploymentType = reader.GetString(8),
        HeadcountRequested = reader.GetInt32(9),
        RequisitionType = reader.GetString(10),
        CostCenter = reader.GetString(11),
        BudgetCode = reader.GetString(12),
        SalaryMin = reader.IsDBNull(13) ? null : reader.GetDecimal(13),
        SalaryMax = reader.IsDBNull(14) ? null : reader.GetDecimal(14),
        Currency = reader.GetString(15),
        Justification = reader.GetString(16),
        JdTemplateId = reader.IsDBNull(17) ? null : reader.GetGuid(17).ToString(),
        JdSnapshot = reader.GetString(18),
        Status = reader.GetString(19),
        SubmittedBy = reader.GetString(20),
        SubmittedByName = reader.GetString(21),
        SubmittedAt = reader.IsDBNull(22) ? null : TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(22)),
        ApprovedBy = reader.GetString(23),
        ApprovedAt = reader.IsDBNull(24) ? null : TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(24)),
        TenantId = string.Empty,
        CreatedAt = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(27)),
        UpdatedAt = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(28))
    };

    // Explicit interface implementations for members whose signatures collide
    // with IPositionRequisitionStore (GetByIdAsync / SoftDeleteAsync).
    Task<Position?> IPositionStore.GetByIdAsync(string id, string tenantId, CancellationToken cancellationToken = default) =>
        GetPositionByIdAsync(id, tenantId, cancellationToken);

    Task IPositionStore.SoftDeleteAsync(string id, string actorId, CancellationToken cancellationToken = default) =>
        SoftDeletePositionAsync(id, actorId, cancellationToken);
}
