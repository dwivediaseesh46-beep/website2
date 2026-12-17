using Npgsql;
using Savior.BuildingBlocks.Common;
using Savior.Infrastructure.Persistence;
using Savior.Modules.Recruitment.Domain;

namespace Savior.Modules.Recruitment.Data;

public interface IApplicationStore
{
    Task<List<RecruitmentApplication>> ListAsync(string tenantId, string? jobPostId, string? stage, string? search, CancellationToken cancellationToken = default);
    Task<RecruitmentApplication?> GetByIdAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<RecruitmentApplication?> FindByJobAndEmailAsync(string jobPostId, string email, string tenantId, CancellationToken cancellationToken = default);
    Task<List<RecruitmentApplication>> ListByEmailAsync(string email, string tenantId, CancellationToken cancellationToken = default);
    Task<int> CountAsync(string tenantId, CancellationToken cancellationToken = default);
    Task<RecruitmentApplication> CreateAsync(RecruitmentApplication application, string actorId, CancellationToken cancellationToken = default);
    Task UpdateStageAsync(string id, string stage, string hrNotes, string confirmedBy, string actorId, CancellationToken cancellationToken = default);
    Task AddStageHistoryAsync(string applicationId, string fromStage, string toStage, string changedBy, string remark, string tenantId, CancellationToken cancellationToken = default);
}

public sealed class ApplicationRepository : IApplicationStore
{
    private const string Columns = """
        id, application_no, job_post_id, role_title, full_name, email, phone, preferred_city,
        current_company, current_role_title, total_experience_years, notice_period_days, current_ctc, expected_ctc,
        linkedin_url, summary, cover_note, resume_file_name, resume_mime_type, source, stage,
        candidate_username, confirmed_by, confirmed_at, hr_notes, created_at, updated_at
        """;

    private readonly IDatabaseConnectionFactory _factory;

    public ApplicationRepository(IDatabaseConnectionFactory factory) => _factory = factory;

    public async Task<List<RecruitmentApplication>> ListAsync(string tenantId, string? jobPostId, string? stage, string? search, CancellationToken cancellationToken = default)
    {
        var where = new List<string> { "tenant_id = @p1", "deleted_at IS NULL" };
        var parameters = new List<NpgsqlParameter> { new("p1", tenantId) };
        var idx = 2;
        if (!string.IsNullOrWhiteSpace(jobPostId) && Guid.TryParse(jobPostId, out var jobGuid))
        {
            where.Add($"job_post_id = @p{idx}");
            parameters.Add(new NpgsqlParameter("p" + idx++, jobGuid));
        }
        if (!string.IsNullOrWhiteSpace(stage))
        {
            where.Add($"stage = @p{idx}");
            parameters.Add(new NpgsqlParameter("p" + idx++, stage.Trim().ToLowerInvariant()));
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            var like = "%" + search.Trim().ToLowerInvariant() + "%";
            where.Add($"(lower(full_name) LIKE @p{idx} OR lower(email) LIKE @p{idx} OR lower(phone) LIKE @p{idx} OR lower(application_no) LIKE @p{idx})");
            parameters.Add(new NpgsqlParameter("p" + idx++, like));
        }

        var apps = new List<RecruitmentApplication>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {Columns} FROM recruitment_applications WHERE {string.Join(" AND ", where)} ORDER BY created_at DESC";
        foreach (var parameter in parameters) command.Parameters.Add(parameter);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            apps.Add(ReadApplication(reader));
        return apps;
    }

    public async Task<RecruitmentApplication?> GetByIdAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {Columns} FROM recruitment_applications WHERE id = @p1 AND tenant_id = @p2 AND deleted_at IS NULL";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", tenantId));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadApplication(reader) : null;
    }

    public async Task<RecruitmentApplication?> FindByJobAndEmailAsync(string jobPostId, string email, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(jobPostId, out var guid)) return null;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {Columns} FROM recruitment_applications WHERE job_post_id = @p1 AND lower(email) = @p2 AND tenant_id = @p3 AND deleted_at IS NULL";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", email.Trim().ToLowerInvariant()));
        command.Parameters.Add(new NpgsqlParameter("p3", tenantId));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadApplication(reader) : null;
    }

    public async Task<List<RecruitmentApplication>> ListByEmailAsync(string email, string tenantId, CancellationToken cancellationToken = default)
    {
        var apps = new List<RecruitmentApplication>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {Columns} FROM recruitment_applications WHERE lower(email) = @p1 AND tenant_id = @p2 AND deleted_at IS NULL ORDER BY created_at DESC";
        command.Parameters.Add(new NpgsqlParameter("p1", email.Trim().ToLowerInvariant()));
        command.Parameters.Add(new NpgsqlParameter("p2", tenantId));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            apps.Add(ReadApplication(reader));
        return apps;
    }

    public async Task<int> CountAsync(string tenantId, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM recruitment_applications WHERE tenant_id = @p1";
        command.Parameters.Add(new NpgsqlParameter("p1", tenantId));
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));
    }

    public async Task<RecruitmentApplication> CreateAsync(RecruitmentApplication app, string actorId, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        app.Id = Guid.NewGuid().ToString();
        app.CreatedAt = nowText;
        app.UpdatedAt = nowText;
        app.Stage = ApplicationStage.Applied;
        app.Status = app.Stage;

        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO recruitment_applications (id, application_no, job_post_id, role_title, full_name, email, phone, preferred_city,
                current_company, current_role_title, total_experience_years, notice_period_days, current_ctc, expected_ctc,
                linkedin_url, summary, cover_note, resume_file_name, resume_mime_type, resume_data_url, source, stage,
                candidate_username, tenant_id, created_id, updated_id, created_date, updated_date, created_at, updated_at)
            VALUES (@p1,@p2,@p3,@p4,@p5,@p6,@p7,@p8,@p9,@p10,@p11,@p12,@p13,@p14,@p15,@p16,@p17,@p18,@p19,@p20,@p21,@p22,@p23,@p24,@p25,@p25,@p26,@p26,@p27,@p27)
            """;
        var i = 1;
        void P(object? v) => command.Parameters.Add(new NpgsqlParameter("p" + i++, v ?? DBNull.Value));

        P(Guid.Parse(app.Id)); P(app.ApplicationNo);
        P(string.IsNullOrEmpty(app.JobPostId) || app.JobPostId == Guid.Empty.ToString() ? null : Guid.Parse(app.JobPostId));
        P(app.RoleTitle);
        P(app.FullName); P(app.Email); P(app.Phone); P(app.PreferredCity);
        P(app.CurrentCompany); P(app.CurrentRole);
        P(app.TotalExperienceYears.HasValue ? (object)app.TotalExperienceYears.Value : null);
        P(app.NoticePeriodDays.HasValue ? (object)app.NoticePeriodDays.Value : null);
        P(app.CurrentCtc); P(app.ExpectedCtc); P(app.LinkedinUrl); P(app.Summary); P(app.CoverNote);
        P(app.ResumeFileName); P(app.ResumeMimeType); P(app.ResumeDataUrl ?? "");
        P(app.Source); P(app.Stage); P(app.CandidateUsername);
        P(app.TenantId); P(actorId); P(now); P(nowText);
        await command.ExecuteNonQueryAsync(cancellationToken);
        return app;
    }

    public async Task UpdateStageAsync(string id, string stage, string hrNotes, string confirmedBy, string actorId, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE recruitment_applications
            SET stage = @p2, hr_notes = @p3, confirmed_by = @p4,
                confirmed_at = CASE WHEN @p4 <> '' THEN @p5 ELSE confirmed_at END,
                updated_id = @p6, updated_date = @p5, updated_at = @p7
            WHERE id = @p1 AND deleted_at IS NULL
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(id)));
        command.Parameters.Add(new NpgsqlParameter("p2", stage));
        command.Parameters.Add(new NpgsqlParameter("p3", hrNotes));
        command.Parameters.Add(new NpgsqlParameter("p4", confirmedBy));
        command.Parameters.Add(new NpgsqlParameter("p5", now));
        command.Parameters.Add(new NpgsqlParameter("p6", actorId));
        command.Parameters.Add(new NpgsqlParameter("p7", TimeFmt.Rfc3339(now)));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task AddStageHistoryAsync(string applicationId, string fromStage, string toStage, string changedBy, string remark, string tenantId, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO recruitment_stage_history (id, application_id, from_stage, to_stage, changed_by, remark, tenant_id, created_id, created_at)
            VALUES (@p1,@p2,@p3,@p4,@p5,@p6,@p7,@p8,@p9)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.NewGuid()));
        command.Parameters.Add(new NpgsqlParameter("p2", Guid.Parse(applicationId)));
        command.Parameters.Add(new NpgsqlParameter("p3", fromStage));
        command.Parameters.Add(new NpgsqlParameter("p4", toStage));
        command.Parameters.Add(new NpgsqlParameter("p5", changedBy));
        command.Parameters.Add(new NpgsqlParameter("p6", remark));
        command.Parameters.Add(new NpgsqlParameter("p7", tenantId));
        command.Parameters.Add(new NpgsqlParameter("p8", changedBy));
        command.Parameters.Add(new NpgsqlParameter("p9", TimeFmt.NowRfc3339()));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public static RecruitmentApplication ReadApplication(NpgsqlDataReader reader)
    {
        var stage = reader.GetString(20);
        return new RecruitmentApplication
        {
            Id = reader.GetGuid(0).ToString(),
            ApplicationNo = reader.GetString(1),
            JobPostId = reader.IsDBNull(2) ? "" : reader.GetGuid(2).ToString(),
            VacancyId = reader.IsDBNull(2) ? "" : reader.GetGuid(2).ToString(),
            RoleTitle = reader.GetString(3),
            FullName = reader.GetString(4),
            Email = reader.GetString(5),
            Phone = reader.GetString(6),
            PreferredCity = reader.GetString(7),
            CurrentCompany = reader.GetString(8),
            CurrentRole = reader.GetString(9),
            TotalExperienceYears = reader.IsDBNull(10) ? null : reader.GetDecimal(10),
            NoticePeriodDays = reader.IsDBNull(11) ? null : reader.GetInt32(11),
            CurrentCtc = reader.GetString(12),
            ExpectedCtc = reader.GetString(13),
            LinkedinUrl = reader.GetString(14),
            Summary = reader.GetString(15),
            CoverNote = reader.GetString(16),
            ResumeFileName = reader.GetString(17),
            ResumeMimeType = reader.GetString(18),
            Source = reader.GetString(19),
            Stage = stage,
            Status = stage,
            CandidateUsername = reader.GetString(21),
            ConfirmedBy = reader.GetString(22),
            ConfirmedAt = reader.IsDBNull(23) ? null : TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(23)),
            HrNotes = reader.GetString(24),
            CreatedAt = reader.GetString(25),
            UpdatedAt = reader.GetString(26)
        };
    }
}
