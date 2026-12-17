using Npgsql;
using Savior.BuildingBlocks.Common;
using Savior.Infrastructure.Persistence;
using Savior.Modules.Recruitment.Domain;

namespace Savior.Modules.Recruitment.Data;

public interface IInterviewOfferStore
{
    Task<List<RecruitmentInterview>> ListInterviewsAsync(string tenantId, string? applicationId, CancellationToken cancellationToken = default);
    Task<RecruitmentInterview> CreateInterviewAsync(RecruitmentInterview interview, string actorId, CancellationToken cancellationToken = default);
    Task<List<RecruitmentOffer>> ListOffersAsync(string tenantId, CancellationToken cancellationToken = default);
    Task<RecruitmentOffer?> GetOfferByIdAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<RecruitmentOffer?> GetOfferByApplicationAsync(string applicationId, string tenantId, CancellationToken cancellationToken = default);
    Task<RecruitmentOffer?> GetLatestOfferByEmailAsync(string email, string tenantId, CancellationToken cancellationToken = default);
    Task<RecruitmentOffer> CreateOfferAsync(RecruitmentOffer offer, string actorId, CancellationToken cancellationToken = default);
    Task UpdateOfferResponseAsync(RecruitmentOffer offer, string actorId, CancellationToken cancellationToken = default);
    Task<List<RecruitmentDocument>> ListDocumentsAsync(string tenantId, string? applicationId, CancellationToken cancellationToken = default);
    Task<RecruitmentDocument?> GetDocumentAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<RecruitmentDocument> CreateDocumentAsync(RecruitmentDocument doc, string actorId, CancellationToken cancellationToken = default);
    Task SoftDeleteDocumentAsync(string id, string actorId, CancellationToken cancellationToken = default);
    Task<string> CreateResignationAsync(string fullName, string email, string employeeCode, string department, string? lastWorkingDay, string reason, string notes, string tenantId, string actorId, CancellationToken cancellationToken = default);
}

public sealed class InterviewOfferRepository : IInterviewOfferStore
{
    private const string InterviewColumns = """
        id, application_id, job_post_id, round, interview_date, interview_time, scheduled_at, duration_minutes,
        interview_mode, venue, interviewers, panel_notes, status, outcome, feedback, created_at
        """;

    private const string OfferColumns = """
        id, application_id, job_post_id, candidate_name, candidate_email, position_title, department, location,
        joining_date, offer_valid_until, ctc_annual, monthly_ctc, terms, hr_name, status, sent_at, responded_at,
        candidate_phone, id_type, id_number, notice_period, signature_name, accepted_terms, start_date_confirmed, notes,
        created_at, updated_at
        """;

    private const string DocumentColumns = """
        id, application_id, doc_category, title, file_name, mime_type, file_size_bytes, file_data_url, notes,
        uploaded_by, uploaded_by_type, created_at
        """;

    private readonly IDatabaseConnectionFactory _factory;

    public InterviewOfferRepository(IDatabaseConnectionFactory factory) => _factory = factory;

    public async Task<List<RecruitmentInterview>> ListInterviewsAsync(string tenantId, string? applicationId, CancellationToken cancellationToken = default)
    {
        var interviews = new List<RecruitmentInterview>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        if (!string.IsNullOrWhiteSpace(applicationId) && Guid.TryParse(applicationId, out var appGuid))
        {
            command.CommandText = $"SELECT {InterviewColumns} FROM recruitment_interviews WHERE tenant_id = @p1 AND application_id = @p2 AND deleted_at IS NULL ORDER BY scheduled_at ASC";
            command.Parameters.Add(new NpgsqlParameter("p1", tenantId));
            command.Parameters.Add(new NpgsqlParameter("p2", appGuid));
        }
        else
        {
            command.CommandText = $"SELECT {InterviewColumns} FROM recruitment_interviews WHERE tenant_id = @p1 AND deleted_at IS NULL ORDER BY scheduled_at ASC";
            command.Parameters.Add(new NpgsqlParameter("p1", tenantId));
        }
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            interviews.Add(ReadInterview(reader));
        return interviews;
    }

    public async Task<RecruitmentInterview> CreateInterviewAsync(RecruitmentInterview interview, string actorId, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        interview.Id = Guid.NewGuid().ToString();
        interview.CreatedAt = nowText;
        interview.Notes = interview.PanelNotes;

        var date = DateTimeOffset.Parse(interview.ScheduledAt);
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO recruitment_interviews (id, application_id, job_post_id, round, interview_date, interview_time, scheduled_at,
                duration_minutes, interview_mode, venue, interviewers, panel_notes, status, outcome, feedback,
                scheduled_by, tenant_id, created_id, updated_id, created_date, updated_date, created_at, updated_at)
            VALUES (@p1,@p2,@p3,@p4,@p5,@p6,@p7,@p8,@p9,@p10,@p11,@p12,@p13,@p14,@p15,@p16,@p17,@p18,@p18,@p19,@p19,@p20,@p20)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(interview.Id)));
        command.Parameters.Add(new NpgsqlParameter("p2", Guid.Parse(interview.ApplicationId)));
        command.Parameters.Add(new NpgsqlParameter("p3", string.IsNullOrEmpty(interview.JobPostId) ? DBNull.Value : Guid.Parse(interview.JobPostId)));
        command.Parameters.Add(new NpgsqlParameter("p4", interview.Round));
        command.Parameters.Add(new NpgsqlParameter("p5", date.Date));
        command.Parameters.Add(new NpgsqlParameter("p6", interview.InterviewTime));
        command.Parameters.Add(new NpgsqlParameter("p7", date));
        command.Parameters.Add(new NpgsqlParameter("p8", interview.DurationMinutes));
        command.Parameters.Add(new NpgsqlParameter("p9", interview.InterviewMode));
        command.Parameters.Add(new NpgsqlParameter("p10", interview.Venue));
        command.Parameters.Add(new NpgsqlParameter("p11", interview.Interviewers.ToArray()));
        command.Parameters.Add(new NpgsqlParameter("p12", interview.PanelNotes));
        command.Parameters.Add(new NpgsqlParameter("p13", interview.Status));
        command.Parameters.Add(new NpgsqlParameter("p14", interview.Outcome));
        command.Parameters.Add(new NpgsqlParameter("p15", interview.Feedback));
        command.Parameters.Add(new NpgsqlParameter("p16", actorId));
        command.Parameters.Add(new NpgsqlParameter("p17", interview.TenantId));
        command.Parameters.Add(new NpgsqlParameter("p18", actorId));
        command.Parameters.Add(new NpgsqlParameter("p19", now));
        command.Parameters.Add(new NpgsqlParameter("p20", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);
        return interview;
    }

    public async Task<List<RecruitmentOffer>> ListOffersAsync(string tenantId, CancellationToken cancellationToken = default)
    {
        var offers = new List<RecruitmentOffer>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {OfferColumns} FROM recruitment_offers WHERE tenant_id = @p1 AND deleted_at IS NULL ORDER BY created_at DESC";
        command.Parameters.Add(new NpgsqlParameter("p1", tenantId));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            offers.Add(ReadOffer(reader));
        return offers;
    }

    public Task<RecruitmentOffer?> GetOfferByIdAsync(string id, string tenantId, CancellationToken cancellationToken = default) =>
        GetOfferAsync($"SELECT {OfferColumns} FROM recruitment_offers WHERE id = @p1 AND tenant_id = @p2 AND deleted_at IS NULL", id, tenantId, cancellationToken);

    public Task<RecruitmentOffer?> GetOfferByApplicationAsync(string applicationId, string tenantId, CancellationToken cancellationToken = default) =>
        GetOfferAsync($"SELECT {OfferColumns} FROM recruitment_offers WHERE application_id = @p1 AND tenant_id = @p2 AND deleted_at IS NULL ORDER BY created_at DESC LIMIT 1", applicationId, tenantId, cancellationToken);

    public async Task<RecruitmentOffer?> GetLatestOfferByEmailAsync(string email, string tenantId, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {OfferColumns} FROM recruitment_offers WHERE lower(candidate_email) = @p1 AND tenant_id = @p2 AND deleted_at IS NULL ORDER BY created_at DESC LIMIT 1";
        command.Parameters.Add(new NpgsqlParameter("p1", email.Trim().ToLowerInvariant()));
        command.Parameters.Add(new NpgsqlParameter("p2", tenantId));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadOffer(reader) : null;
    }

    private async Task<RecruitmentOffer?> GetOfferAsync(string sql, string id, string tenantId, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", tenantId));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadOffer(reader) : null;
    }

    public async Task<RecruitmentOffer> CreateOfferAsync(RecruitmentOffer offer, string actorId, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        offer.Id = Guid.NewGuid().ToString();
        offer.CreatedAt = nowText;
        offer.UpdatedAt = nowText;
        offer.RoleTitle = offer.PositionTitle;
        if (offer.Status == "sent") offer.SentAt = nowText;

        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO recruitment_offers (id, application_id, job_post_id, candidate_name, candidate_email, position_title,
                department, location, joining_date, offer_valid_until, ctc_annual, monthly_ctc, terms, hr_name, status, sent_at,
                tenant_id, created_id, updated_id, created_date, updated_date, created_at, updated_at)
            VALUES (@p1,@p2,@p3,@p4,@p5,@p6,@p7,@p8,@p9,@p10,@p11,@p12,@p13,@p14,@p15,@p16,@p17,@p18,@p18,@p19,@p19,@p20,@p20)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(offer.Id)));
        command.Parameters.Add(new NpgsqlParameter("p2", Guid.Parse(offer.ApplicationId)));
        command.Parameters.Add(new NpgsqlParameter("p3", string.IsNullOrEmpty(offer.JobPostId) ? DBNull.Value : Guid.Parse(offer.JobPostId)));
        command.Parameters.Add(new NpgsqlParameter("p4", offer.CandidateName));
        command.Parameters.Add(new NpgsqlParameter("p5", offer.CandidateEmail));
        command.Parameters.Add(new NpgsqlParameter("p6", offer.PositionTitle));
        command.Parameters.Add(new NpgsqlParameter("p7", offer.Department));
        command.Parameters.Add(new NpgsqlParameter("p8", offer.Location));
        command.Parameters.Add(new NpgsqlParameter("p9", string.IsNullOrEmpty(offer.JoiningDate) ? DBNull.Value : DateTimeOffset.Parse(offer.JoiningDate).Date));
        command.Parameters.Add(new NpgsqlParameter("p10", string.IsNullOrEmpty(offer.OfferValidUntil) ? DBNull.Value : DateTimeOffset.Parse(offer.OfferValidUntil).Date));
        command.Parameters.Add(new NpgsqlParameter("p11", offer.CtcAnnual));
        command.Parameters.Add(new NpgsqlParameter("p12", offer.MonthlyCtc));
        command.Parameters.Add(new NpgsqlParameter("p13", offer.Terms));
        command.Parameters.Add(new NpgsqlParameter("p14", offer.HrName));
        command.Parameters.Add(new NpgsqlParameter("p15", offer.Status));
        command.Parameters.Add(new NpgsqlParameter("p16", offer.SentAt is null ? DBNull.Value : DateTimeOffset.Parse(offer.SentAt)));
        command.Parameters.Add(new NpgsqlParameter("p17", offer.TenantId));
        command.Parameters.Add(new NpgsqlParameter("p18", actorId));
        command.Parameters.Add(new NpgsqlParameter("p19", now));
        command.Parameters.Add(new NpgsqlParameter("p20", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);
        return offer;
    }

    public async Task UpdateOfferResponseAsync(RecruitmentOffer offer, string actorId, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE recruitment_offers SET status = @p2, responded_at = @p3, candidate_name = @p4, candidate_phone = @p5,
                id_type = @p6, id_number = @p7, notice_period = @p8, signature_name = @p9,
                accepted_terms = @p10, start_date_confirmed = @p11, notes = @p12,
                updated_id = @p13, updated_date = @p3, updated_at = @p14
            WHERE id = @p1 AND deleted_at IS NULL
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(offer.Id)));
        command.Parameters.Add(new NpgsqlParameter("p2", offer.Status));
        command.Parameters.Add(new NpgsqlParameter("p3", now));
        command.Parameters.Add(new NpgsqlParameter("p4", offer.CandidateName));
        command.Parameters.Add(new NpgsqlParameter("p5", offer.CandidatePhone));
        command.Parameters.Add(new NpgsqlParameter("p6", offer.IdType));
        command.Parameters.Add(new NpgsqlParameter("p7", offer.IdNumber));
        command.Parameters.Add(new NpgsqlParameter("p8", offer.NoticePeriod));
        command.Parameters.Add(new NpgsqlParameter("p9", offer.Signature));
        command.Parameters.Add(new NpgsqlParameter("p10", (object?)offer.AcceptedTerms ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p11", (object?)offer.StartDateConfirmed ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p12", offer.Notes));
        command.Parameters.Add(new NpgsqlParameter("p13", actorId));
        command.Parameters.Add(new NpgsqlParameter("p14", TimeFmt.Rfc3339(now)));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<List<RecruitmentDocument>> ListDocumentsAsync(string tenantId, string? applicationId, CancellationToken cancellationToken = default)
    {
        var docs = new List<RecruitmentDocument>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        if (!string.IsNullOrWhiteSpace(applicationId) && Guid.TryParse(applicationId, out var appGuid))
        {
            command.CommandText = $"SELECT {DocumentColumns} FROM recruitment_documents WHERE tenant_id = @p1 AND application_id = @p2 AND deleted_at IS NULL ORDER BY created_at DESC";
            command.Parameters.Add(new NpgsqlParameter("p1", tenantId));
            command.Parameters.Add(new NpgsqlParameter("p2", appGuid));
        }
        else
        {
            command.CommandText = $"SELECT {DocumentColumns} FROM recruitment_documents WHERE tenant_id = @p1 AND deleted_at IS NULL ORDER BY created_at DESC";
            command.Parameters.Add(new NpgsqlParameter("p1", tenantId));
        }
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            docs.Add(ReadDocument(reader));
        return docs;
    }

    public async Task<RecruitmentDocument?> GetDocumentAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {DocumentColumns} FROM recruitment_documents WHERE id = @p1 AND tenant_id = @p2 AND deleted_at IS NULL";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", tenantId));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadDocument(reader) : null;
    }

    public async Task<RecruitmentDocument> CreateDocumentAsync(RecruitmentDocument doc, string actorId, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        doc.Id = Guid.NewGuid().ToString();
        doc.CreatedAt = nowText;

        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO recruitment_documents (id, application_id, doc_category, title, file_name, mime_type, file_size_bytes,
                file_data_url, notes, uploaded_by, uploaded_by_type, tenant_id, created_id, updated_id, created_date, updated_date, created_at, updated_at)
            VALUES (@p1,@p2,@p3,@p4,@p5,@p6,@p7,@p8,@p9,@p10,@p11,@p12,@p13,@p13,@p14,@p14,@p15,@p15)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(doc.Id)));
        command.Parameters.Add(new NpgsqlParameter("p2", Guid.Parse(doc.ApplicationId)));
        command.Parameters.Add(new NpgsqlParameter("p3", doc.DocCategory));
        command.Parameters.Add(new NpgsqlParameter("p4", doc.Title));
        command.Parameters.Add(new NpgsqlParameter("p5", doc.FileName));
        command.Parameters.Add(new NpgsqlParameter("p6", doc.MimeType));
        command.Parameters.Add(new NpgsqlParameter("p7", doc.FileSizeBytes));
        command.Parameters.Add(new NpgsqlParameter("p8", doc.FileDataUrl));
        command.Parameters.Add(new NpgsqlParameter("p9", doc.Notes));
        command.Parameters.Add(new NpgsqlParameter("p10", (object?)doc.UploadedBy ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p11", doc.UploadedByType));
        command.Parameters.Add(new NpgsqlParameter("p12", doc.TenantId));
        command.Parameters.Add(new NpgsqlParameter("p13", actorId));
        command.Parameters.Add(new NpgsqlParameter("p14", now));
        command.Parameters.Add(new NpgsqlParameter("p15", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);
        return doc;
    }

    public async Task SoftDeleteDocumentAsync(string id, string actorId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "UPDATE recruitment_documents SET deleted_at = now(), updated_id = @p2, updated_date = now(), updated_at = @p3 WHERE id = @p1 AND deleted_at IS NULL";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", actorId));
        command.Parameters.Add(new NpgsqlParameter("p3", TimeFmt.NowRfc3339()));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<string> CreateResignationAsync(string fullName, string email, string employeeCode, string department, string? lastWorkingDay, string reason, string notes, string tenantId, string actorId, CancellationToken cancellationToken = default)
    {
        var id = Guid.NewGuid().ToString();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO recruitment_resignations (id, full_name, email, employee_code, department, last_working_day, reason, notes, tenant_id, created_id, created_at)
            VALUES (@p1,@p2,@p3,@p4,@p5,@p6,@p7,@p8,@p9,@p10,@p11)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(id)));
        command.Parameters.Add(new NpgsqlParameter("p2", fullName));
        command.Parameters.Add(new NpgsqlParameter("p3", email));
        command.Parameters.Add(new NpgsqlParameter("p4", employeeCode));
        command.Parameters.Add(new NpgsqlParameter("p5", department));
        command.Parameters.Add(new NpgsqlParameter("p6", string.IsNullOrEmpty(lastWorkingDay) ? DBNull.Value : DateTimeOffset.Parse(lastWorkingDay).Date));
        command.Parameters.Add(new NpgsqlParameter("p7", reason));
        command.Parameters.Add(new NpgsqlParameter("p8", notes));
        command.Parameters.Add(new NpgsqlParameter("p9", tenantId));
        command.Parameters.Add(new NpgsqlParameter("p10", actorId));
        command.Parameters.Add(new NpgsqlParameter("p11", TimeFmt.NowRfc3339()));
        await command.ExecuteNonQueryAsync(cancellationToken);
        return id;
    }

    private static RecruitmentInterview ReadInterview(NpgsqlDataReader reader)
    {
        var notes = reader.GetString(11);
        return new RecruitmentInterview
        {
            Id = reader.GetGuid(0).ToString(),
            ApplicationId = reader.GetGuid(1).ToString(),
            JobPostId = reader.IsDBNull(2) ? null : reader.GetGuid(2).ToString(),
            Round = reader.GetString(3),
            InterviewDate = reader.GetFieldValue<DateTimeOffset>(4).ToString("yyyy-MM-dd"),
            InterviewTime = reader.GetString(5),
            ScheduledAt = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(6)),
            DurationMinutes = reader.GetInt32(7),
            InterviewMode = reader.GetString(8),
            Venue = reader.GetString(9),
            Interviewers = reader.IsDBNull(10) ? new List<string>() : reader.GetFieldValue<string[]>(10).ToList(),
            PanelNotes = notes,
            Notes = notes,
            Status = reader.GetString(12),
            Outcome = reader.GetString(13),
            Feedback = reader.GetString(14),
            CreatedAt = reader.GetString(15)
        };
    }

    private static RecruitmentOffer ReadOffer(NpgsqlDataReader reader)
    {
        var position = reader.GetString(5);
        return new RecruitmentOffer
        {
            Id = reader.GetGuid(0).ToString(),
            ApplicationId = reader.GetGuid(1).ToString(),
            JobPostId = reader.IsDBNull(2) ? null : reader.GetGuid(2).ToString(),
            CandidateName = reader.GetString(3),
            CandidateEmail = reader.GetString(4),
            PositionTitle = position,
            RoleTitle = position,
            Department = reader.GetString(6),
            Location = reader.GetString(7),
            JoiningDate = reader.IsDBNull(8) ? null : reader.GetFieldValue<DateTimeOffset>(8).ToString("yyyy-MM-dd"),
            OfferValidUntil = reader.IsDBNull(9) ? null : reader.GetFieldValue<DateTimeOffset>(9).ToString("yyyy-MM-dd"),
            CtcAnnual = reader.GetString(10),
            MonthlyCtc = reader.GetString(11),
            Terms = reader.GetString(12),
            HrName = reader.GetString(13),
            Status = reader.GetString(14),
            SentAt = reader.IsDBNull(15) ? null : TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(15)),
            RespondedAt = reader.IsDBNull(16) ? null : TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(16)),
            CandidatePhone = reader.GetString(17),
            IdType = reader.GetString(18),
            IdNumber = reader.GetString(19),
            NoticePeriod = reader.GetString(20),
            Signature = reader.GetString(21),
            AcceptedTerms = reader.IsDBNull(22) ? null : reader.GetBoolean(22),
            StartDateConfirmed = reader.IsDBNull(23) ? null : reader.GetBoolean(23),
            Notes = reader.GetString(24),
            CreatedAt = reader.GetString(25),
            UpdatedAt = reader.GetString(26)
        };
    }

    private static RecruitmentDocument ReadDocument(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0).ToString(),
        ApplicationId = reader.GetGuid(1).ToString(),
        DocCategory = reader.GetString(2),
        Title = reader.GetString(3),
        FileName = reader.GetString(4),
        MimeType = reader.GetString(5),
        FileSizeBytes = reader.GetInt64(6),
        FileDataUrl = reader.GetString(7),
        Notes = reader.GetString(8),
        UploadedBy = reader.IsDBNull(9) ? null : reader.GetString(9),
        UploadedByType = reader.GetString(10),
        CreatedAt = reader.GetString(11)
    };
}
