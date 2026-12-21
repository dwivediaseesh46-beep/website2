using Npgsql;
using Savior.BuildingBlocks.Common;
using Savior.BuildingBlocks.Tenancy;
using Savior.Infrastructure.Persistence;
using Savior.Modules.Training.Domain;

namespace Savior.Modules.Training.Data;

public sealed partial class TrainingRepository : ITrainingStore
{
    private const string ProgramSelect = """
        SELECT id, code, title, category, description, agenda, prerequisites, trainer, mode,
            duration_hours, scheduled_date, scheduled_time, venue, seats, enrolled_count,
            is_active, is_published, tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''),
            created_date, updated_date, created_at, updated_at, deleted_at
        FROM training_programs
        """;

    private const string EnrollmentSelect = """
        SELECT id, training_id, candidate_name, user_id, status, enrolled_at, started_at, completed_at,
            scheduled_date, mode, feedback_rating, feedback_comments, tenant_id, COALESCE(created_id, ''), created_date
        FROM training_enrollments
        """;

    private const string SessionSelect = """
        SELECT id, training_id, title, description, trainer, scheduled_date, scheduled_time, venue,
            duration_hours, tenant_id, COALESCE(created_id, ''), created_date
        FROM training_sessions
        """;

    private const string FeedbackSelect = """
        SELECT id, enrollment_id, rating, comments, submitted_at, tenant_id, COALESCE(created_id, '')
        FROM training_feedback
        """;

    private const string CertificateSelect = """
        SELECT id, enrollment_id, certificate_no, issued_at, tenant_id, COALESCE(created_id, '')
        FROM training_certificates
        """;

    private readonly IDatabaseConnectionFactory _factory;

    public TrainingRepository(IDatabaseConnectionFactory factory) => _factory = factory;

    public async Task<List<TrainingProgram>> ListProgramsAsync(string tenantId, bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        var programs = new List<TrainingProgram>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        var sql = ProgramSelect + " WHERE tenant_id = @p1 AND deleted_at IS NULL";
        if (!includeInactive) sql += " AND is_active = true";
        sql += " ORDER BY created_date DESC";
        command.CommandText = sql;
        command.Parameters.Add(new NpgsqlParameter("p1", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            programs.Add(ReadProgram(reader));
        return programs;
    }

    public async Task<TrainingProgram?> GetProgramAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = ProgramSelect + " WHERE id = @p1 AND tenant_id = @p2 AND deleted_at IS NULL";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadProgram(reader) : null;
    }

    public async Task<TrainingProgram> CreateProgramAsync(TrainingProgram program, string actorId, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        var id = Guid.NewGuid().ToString();
        program.Id = id;
        program.CreatedDate = nowText;
        program.UpdatedDate = nowText;
        program.CreatedAt = nowText;
        program.UpdatedAt = nowText;
        program.CreatedId = actorId;
        program.UpdatedId = actorId;

        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO training_programs (id, code, title, category, description, agenda, prerequisites, trainer, mode,
                duration_hours, scheduled_date, scheduled_time, venue, seats, enrolled_count,
                is_active, is_published, tenant_id, created_id, updated_id, created_date, updated_date, created_at, updated_at)
            VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12, $13, $14, 0,
                $15, $16, $17, $18, $18, $19, $19, $19, $19)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(id)));
        command.Parameters.Add(new NpgsqlParameter("p2", program.Code));
        command.Parameters.Add(new NpgsqlParameter("p3", program.Title));
        command.Parameters.Add(new NpgsqlParameter("p4", program.Category));
        command.Parameters.Add(new NpgsqlParameter("p5", program.Description));
        command.Parameters.Add(new NpgsqlParameter("p6", program.Agenda ?? ""));
        command.Parameters.Add(new NpgsqlParameter("p7", program.Prerequisites ?? ""));
        command.Parameters.Add(new NpgsqlParameter("p8", program.Trainer));
        command.Parameters.Add(new NpgsqlParameter("p9", program.Mode));
        command.Parameters.Add(new NpgsqlParameter("p10", program.DurationHours));
        command.Parameters.Add(new NpgsqlParameter("p11", program.ScheduledDate));
        command.Parameters.Add(new NpgsqlParameter("p12", program.ScheduledTime));
        command.Parameters.Add(new NpgsqlParameter("p13", program.Venue));
        command.Parameters.Add(new NpgsqlParameter("p14", program.Seats));
        command.Parameters.Add(new NpgsqlParameter("p15", program.IsActive));
        command.Parameters.Add(new NpgsqlParameter("p16", program.IsPublished));
        command.Parameters.Add(new NpgsqlParameter("p17", TenantContext.TenantOrDefault(program.TenantId)));
        command.Parameters.Add(new NpgsqlParameter("p18", actorId));
        command.Parameters.Add(new NpgsqlParameter("p19", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);
        return program;
    }

    public async Task<TrainingProgram> UpdateProgramAsync(TrainingProgram program, string actorId, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        program.UpdatedDate = nowText;
        program.UpdatedAt = nowText;
        program.UpdatedId = actorId;

        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE training_programs SET code = $2, title = $3, category = $4, description = $5,
                agenda = $6, prerequisites = $7, trainer = $8, mode = $9, duration_hours = $10,
                scheduled_date = $11, scheduled_time = $12, venue = $13, seats = $14,
                is_active = $15, is_published = $16, updated_id = $17, updated_date = $18, updated_at = $18
            WHERE id = $1 AND tenant_id = $19 AND deleted_at IS NULL
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(program.Id)));
        command.Parameters.Add(new NpgsqlParameter("p2", program.Code));
        command.Parameters.Add(new NpgsqlParameter("p3", program.Title));
        command.Parameters.Add(new NpgsqlParameter("p4", program.Category));
        command.Parameters.Add(new NpgsqlParameter("p5", program.Description));
        command.Parameters.Add(new NpgsqlParameter("p6", program.Agenda ?? ""));
        command.Parameters.Add(new NpgsqlParameter("p7", program.Prerequisites ?? ""));
        command.Parameters.Add(new NpgsqlParameter("p8", program.Trainer));
        command.Parameters.Add(new NpgsqlParameter("p9", program.Mode));
        command.Parameters.Add(new NpgsqlParameter("p10", program.DurationHours));
        command.Parameters.Add(new NpgsqlParameter("p11", program.ScheduledDate));
        command.Parameters.Add(new NpgsqlParameter("p12", program.ScheduledTime));
        command.Parameters.Add(new NpgsqlParameter("p13", program.Venue));
        command.Parameters.Add(new NpgsqlParameter("p14", program.Seats));
        command.Parameters.Add(new NpgsqlParameter("p15", program.IsActive));
        command.Parameters.Add(new NpgsqlParameter("p16", program.IsPublished));
        command.Parameters.Add(new NpgsqlParameter("p17", actorId));
        command.Parameters.Add(new NpgsqlParameter("p18", nowText));
        command.Parameters.Add(new NpgsqlParameter("p19", TenantContext.TenantOrDefault(program.TenantId)));
        await command.ExecuteNonQueryAsync(cancellationToken);
        return program;
    }

    public async Task SoftDeleteProgramAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);

        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE training_programs SET deleted_at = now(), updated_id = $2, updated_date = $3, updated_at = $3
            WHERE id = $1 AND tenant_id = $4 AND deleted_at IS NULL
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(id)));
        command.Parameters.Add(new NpgsqlParameter("p2", actorId));
        command.Parameters.Add(new NpgsqlParameter("p3", nowText));
        command.Parameters.Add(new NpgsqlParameter("p4", TenantContext.TenantOrDefault(tenantId)));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<List<TrainingProgram>> ListCatalogAsync(string tenantId, bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        var programs = new List<TrainingProgram>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        var sql = ProgramSelect + " WHERE tenant_id = @p1 AND is_published = true AND deleted_at IS NULL";
        if (!includeInactive) sql += " AND is_active = true";
        sql += " ORDER BY scheduled_date ASC, title ASC";
        command.CommandText = sql;
        command.Parameters.Add(new NpgsqlParameter("p1", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            programs.Add(ReadProgram(reader));
        return programs;
    }

    public async Task<List<TrainingEnrollment>> ListEnrollmentsAsync(string tenantId, string? trainingId = null, string? userId = null, CancellationToken cancellationToken = default)
    {
        var enrollments = new List<TrainingEnrollment>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        var sql = EnrollmentSelect + " WHERE tenant_id = @p1 AND deleted_at IS NULL";
        var paramIndex = 2;
        if (!string.IsNullOrEmpty(trainingId))
        {
            sql += $" AND training_id = @p{paramIndex++}";
        }
        if (!string.IsNullOrEmpty(userId))
        {
            sql += $" AND user_id = @p{paramIndex++}";
        }
        sql += " ORDER BY enrolled_at DESC";
        command.CommandText = sql;
        command.Parameters.Add(new NpgsqlParameter("p1", TenantContext.TenantOrDefault(tenantId)));
        if (!string.IsNullOrEmpty(trainingId))
            command.Parameters.Add(new NpgsqlParameter("p2", trainingId));
        if (!string.IsNullOrEmpty(userId))
        {
            var pIndex = trainingId != null ? 3 : 2;
            command.Parameters.Add(new NpgsqlParameter($"p{pIndex}", userId));
        }
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            enrollments.Add(ReadEnrollment(reader));
        return enrollments;
    }

    public async Task<TrainingEnrollment?> GetEnrollmentAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = EnrollmentSelect + " WHERE id = @p1 AND tenant_id = @p2 AND deleted_at IS NULL";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadEnrollment(reader) : null;
    }

    public async Task<TrainingEnrollment> CreateEnrollmentAsync(TrainingEnrollment enrollment, string actorId, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        var id = Guid.NewGuid().ToString();
        enrollment.Id = id;
        enrollment.CreatedDate = nowText;
        enrollment.CreatedId = actorId;
        enrollment.EnrolledAt = nowText;

        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO training_enrollments (id, training_id, candidate_name, user_id, status, enrolled_at,
                started_at, completed_at, scheduled_date, mode, feedback_rating, feedback_comments,
                tenant_id, created_id, created_date)
            VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12, $13, $14, $15)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(id)));
        command.Parameters.Add(new NpgsqlParameter("p2", enrollment.TrainingId));
        command.Parameters.Add(new NpgsqlParameter("p3", enrollment.CandidateName));
        command.Parameters.Add(new NpgsqlParameter("p4", enrollment.UserId));
        command.Parameters.Add(new NpgsqlParameter("p5", enrollment.Status));
        command.Parameters.Add(new NpgsqlParameter("p6", enrollment.EnrolledAt ?? nowText));
        command.Parameters.Add(new NpgsqlParameter("p7", enrollment.StartedAt ?? (object)DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p8", enrollment.CompletedAt ?? (object)DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p9", enrollment.ScheduledDate ?? (object)DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p10", enrollment.Mode ?? (object)DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p11", enrollment.FeedbackRating ?? (object)DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p12", enrollment.FeedbackComments ?? (object)DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p13", TenantContext.TenantOrDefault(enrollment.TenantId)));
        command.Parameters.Add(new NpgsqlParameter("p14", actorId));
        command.Parameters.Add(new NpgsqlParameter("p15", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);
        return enrollment;
    }

    public async Task<TrainingEnrollment> UpdateEnrollmentAsync(TrainingEnrollment enrollment, string actorId, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE training_enrollments SET candidate_name = $2, user_id = $3, status = $4,
                started_at = $5, completed_at = $6, scheduled_date = $7, mode = $8,
                feedback_rating = $9, feedback_comments = $10
            WHERE id = $1 AND tenant_id = $11 AND deleted_at IS NULL
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(enrollment.Id)));
        command.Parameters.Add(new NpgsqlParameter("p2", enrollment.CandidateName));
        command.Parameters.Add(new NpgsqlParameter("p3", enrollment.UserId));
        command.Parameters.Add(new NpgsqlParameter("p4", enrollment.Status));
        command.Parameters.Add(new NpgsqlParameter("p5", enrollment.StartedAt ?? (object)DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p6", enrollment.CompletedAt ?? (object)DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p7", enrollment.ScheduledDate ?? (object)DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p8", enrollment.Mode ?? (object)DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p9", enrollment.FeedbackRating ?? (object)DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p10", enrollment.FeedbackComments ?? (object)DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p11", TenantContext.TenantOrDefault(enrollment.TenantId)));
        await command.ExecuteNonQueryAsync(cancellationToken);
        return enrollment;
    }

    public async Task<bool> EnrollmentExistsAsync(string trainingId, string userId, string tenantId, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT EXISTS(SELECT 1 FROM training_enrollments
                          WHERE training_id = @p1 AND user_id = @p2 AND tenant_id = @p3 AND deleted_at IS NULL)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", trainingId));
        command.Parameters.Add(new NpgsqlParameter("p2", userId));
        command.Parameters.Add(new NpgsqlParameter("p3", TenantContext.TenantOrDefault(tenantId)));
        var result = await command.ExecuteScalarAsync(cancellationToken);
        return result is true;
    }

    public async Task<int> CountEnrollmentsAsync(string trainingId, string tenantId, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT COUNT(*) FROM training_enrollments
            WHERE training_id = @p1 AND tenant_id = @p2 AND deleted_at IS NULL
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", trainingId));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        var result = await command.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt32(result);
    }

    public async Task<List<TrainingSession>> ListSessionsAsync(string tenantId, string? trainingId = null, CancellationToken cancellationToken = default)
    {
        var sessions = new List<TrainingSession>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        var sql = SessionSelect + " WHERE tenant_id = @p1";
        if (!string.IsNullOrEmpty(trainingId))
        {
            sql += " AND training_id = @p2";
        }
        sql += " ORDER BY scheduled_date ASC";
        command.CommandText = sql;
        command.Parameters.Add(new NpgsqlParameter("p1", TenantContext.TenantOrDefault(tenantId)));
        if (!string.IsNullOrEmpty(trainingId))
            command.Parameters.Add(new NpgsqlParameter("p2", trainingId));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            sessions.Add(ReadSession(reader));
        return sessions;
    }

    public async Task<TrainingSession?> GetSessionAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = SessionSelect + " WHERE id = @p1 AND tenant_id = @p2";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadSession(reader) : null;
    }

    public async Task<TrainingSession> CreateSessionAsync(TrainingSession session, string actorId, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        var id = Guid.NewGuid().ToString();
        session.Id = id;
        session.CreatedDate = nowText;
        session.CreatedId = actorId;

        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO training_sessions (id, training_id, title, description, trainer, scheduled_date,
                scheduled_time, venue, duration_hours, tenant_id, created_id, created_date)
            VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(id)));
        command.Parameters.Add(new NpgsqlParameter("p2", session.TrainingId));
        command.Parameters.Add(new NpgsqlParameter("p3", session.Title));
        command.Parameters.Add(new NpgsqlParameter("p4", session.Description));
        command.Parameters.Add(new NpgsqlParameter("p5", session.Trainer));
        command.Parameters.Add(new NpgsqlParameter("p6", session.ScheduledDate));
        command.Parameters.Add(new NpgsqlParameter("p7", session.ScheduledTime));
        command.Parameters.Add(new NpgsqlParameter("p8", session.Venue));
        command.Parameters.Add(new NpgsqlParameter("p9", session.DurationHours));
        command.Parameters.Add(new NpgsqlParameter("p10", TenantContext.TenantOrDefault(session.TenantId)));
        command.Parameters.Add(new NpgsqlParameter("p11", actorId));
        command.Parameters.Add(new NpgsqlParameter("p12", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);
        return session;
    }

    public async Task<TrainingFeedback> CreateFeedbackAsync(TrainingFeedback feedback, string actorId, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        var id = Guid.NewGuid().ToString();
        feedback.Id = id;
        feedback.SubmittedAt = nowText;
        feedback.CreatedDate = nowText;
        feedback.CreatedId = actorId;

        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO training_feedback (id, enrollment_id, rating, comments, submitted_at,
                tenant_id, created_id)
            VALUES ($1, $2, $3, $4, $5, $6, $7)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(id)));
        command.Parameters.Add(new NpgsqlParameter("p2", feedback.EnrollmentId));
        command.Parameters.Add(new NpgsqlParameter("p3", feedback.Rating));
        command.Parameters.Add(new NpgsqlParameter("p4", feedback.Comments));
        command.Parameters.Add(new NpgsqlParameter("p5", nowText));
        command.Parameters.Add(new NpgsqlParameter("p6", TenantContext.TenantOrDefault(feedback.TenantId)));
        command.Parameters.Add(new NpgsqlParameter("p7", actorId));
        await command.ExecuteNonQueryAsync(cancellationToken);
        return feedback;
    }

    public async Task<List<TrainingFeedback>> ListFeedbackAsync(string tenantId, string? enrollmentId = null, CancellationToken cancellationToken = default)
    {
        var feedbacks = new List<TrainingFeedback>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        var sql = FeedbackSelect + " WHERE tenant_id = @p1";
        if (!string.IsNullOrEmpty(enrollmentId))
        {
            sql += " AND enrollment_id = @p2";
        }
        sql += " ORDER BY submitted_at DESC";
        command.CommandText = sql;
        command.Parameters.Add(new NpgsqlParameter("p1", TenantContext.TenantOrDefault(tenantId)));
        if (!string.IsNullOrEmpty(enrollmentId))
            command.Parameters.Add(new NpgsqlParameter("p2", enrollmentId));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            feedbacks.Add(ReadFeedback(reader));
        return feedbacks;
    }

    public async Task<TrainingCertificate?> GetCertificateAsync(string enrollmentId, string tenantId, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = CertificateSelect + " WHERE enrollment_id = @p1 AND tenant_id = @p2";
        command.Parameters.Add(new NpgsqlParameter("p1", enrollmentId));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadCertificate(reader) : null;
    }

    public async Task<TrainingCertificate> IssueCertificateAsync(TrainingCertificate certificate, string actorId, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        var id = Guid.NewGuid().ToString();
        certificate.Id = id;
        certificate.IssuedAt = nowText;
        certificate.CreatedDate = nowText;
        certificate.CreatedId = actorId;

        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO training_certificates (id, enrollment_id, certificate_no, issued_at,
                tenant_id, created_id)
            VALUES ($1, $2, $3, $4, $5, $6)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(id)));
        command.Parameters.Add(new NpgsqlParameter("p2", certificate.EnrollmentId));
        command.Parameters.Add(new NpgsqlParameter("p3", certificate.CertificateNo));
        command.Parameters.Add(new NpgsqlParameter("p4", nowText));
        command.Parameters.Add(new NpgsqlParameter("p5", TenantContext.TenantOrDefault(certificate.TenantId)));
        command.Parameters.Add(new NpgsqlParameter("p6", actorId));
        await command.ExecuteNonQueryAsync(cancellationToken);
        return certificate;
    }

    private static TrainingProgram ReadProgram(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0).ToString(),
        Code = reader.GetString(1),
        Title = reader.GetString(2),
        Category = reader.GetString(3),
        Description = reader.GetString(4),
        Agenda = reader.IsDBNull(5) ? null : reader.GetString(5),
        Prerequisites = reader.IsDBNull(6) ? null : reader.GetString(6),
        Trainer = reader.GetString(7),
        Mode = reader.GetString(8),
        DurationHours = reader.GetDecimal(9),
        ScheduledDate = reader.GetString(10),
        ScheduledTime = reader.GetString(11),
        Venue = reader.GetString(12),
        Seats = reader.GetInt32(13),
        EnrolledCount = reader.GetInt32(14),
        IsActive = reader.GetBoolean(15),
        IsPublished = reader.GetBoolean(16),
        TenantId = reader.GetString(17),
        CreatedId = reader.GetString(18),
        UpdatedId = reader.GetString(19),
        CreatedDate = reader.GetString(20),
        UpdatedDate = reader.GetString(21),
        CreatedAt = reader.GetString(22),
        UpdatedAt = reader.GetString(23),
        DeletedAt = reader.IsDBNull(24) ? null : reader.GetString(24)
    };

    private static TrainingEnrollment ReadEnrollment(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0).ToString(),
        TrainingId = reader.GetGuid(1).ToString(),
        CandidateName = reader.GetString(3),
        UserId = reader.GetString(4),
        Status = reader.GetString(5),
        EnrolledAt = reader.IsDBNull(6) ? null : reader.GetString(6),
        StartedAt = reader.IsDBNull(7) ? null : reader.GetString(7),
        CompletedAt = reader.IsDBNull(8) ? null : reader.GetString(8),
        ScheduledDate = reader.IsDBNull(9) ? null : reader.GetString(9),
        Mode = reader.IsDBNull(10) ? null : reader.GetString(10),
        FeedbackRating = reader.IsDBNull(11) ? null : reader.GetInt32(11),
        FeedbackComments = reader.IsDBNull(12) ? null : reader.GetString(12),
        TenantId = reader.GetString(13),
        CreatedId = reader.GetString(14),
        CreatedDate = reader.GetString(15)
    };

    private static TrainingSession ReadSession(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0).ToString(),
        TrainingId = reader.GetGuid(1).ToString(),
        Title = reader.GetString(2),
        Description = reader.IsDBNull(3) ? "" : reader.GetString(3),
        Trainer = reader.GetString(4),
        ScheduledDate = reader.GetString(5),
        ScheduledTime = reader.GetString(6),
        Venue = reader.GetString(7),
        DurationHours = reader.GetDecimal(8),
        TenantId = reader.GetString(9),
        CreatedId = reader.GetString(10),
        CreatedDate = reader.GetString(11)
    };

    private static TrainingFeedback ReadFeedback(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0).ToString(),
        EnrollmentId = reader.GetGuid(1).ToString(),
        Rating = reader.GetInt32(2),
        Comments = reader.GetString(3),
        SubmittedAt = reader.IsDBNull(4) ? null : reader.GetString(4),
        TenantId = reader.GetString(5),
        CreatedId = reader.GetString(6),
        CreatedDate = ""
    };

    private static TrainingCertificate ReadCertificate(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0).ToString(),
        EnrollmentId = reader.GetGuid(1).ToString(),
        CertificateNo = reader.GetString(2),
        IssuedAt = reader.IsDBNull(3) ? null : reader.GetString(3),
        TenantId = reader.GetString(4),
        CreatedId = reader.GetString(5),
        CreatedDate = ""
    };
}