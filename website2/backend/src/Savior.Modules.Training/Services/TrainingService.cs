using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Savior.BuildingBlocks.Auditing;
using Savior.BuildingBlocks.Common;
using Savior.BuildingBlocks.Errors;
using Savior.BuildingBlocks.Http;
using Savior.Modules.Training.Data;
using Savior.Modules.Training.Domain;

namespace Savior.Modules.Training.Services;

public sealed class CreateTrainingProgramRequest
{
    public string Code { get; set; } = "";
    public string Title { get; set; } = "";
    public string Category { get; set; } = "";
    public string Description { get; set; } = "";
    public string? Agenda { get; set; }
    public string? Prerequisites { get; set; }
    public string Trainer { get; set; } = "";
    public string Mode { get; set; } = "Online";
    public decimal DurationHours { get; set; } = 2;
    public string ScheduledDate { get; set; } = "";
    public string ScheduledTime { get; set; } = "";
    public string Venue { get; set; } = "";
    public int Seats { get; set; } = 30;
    public bool IsActive { get; set; } = true;
    public bool IsPublished { get; set; } = true;
}

public sealed class UpdateTrainingProgramRequest
{
    public string? Code { get; set; }
    public string? Title { get; set; }
    public string? Category { get; set; }
    public string? Description { get; set; }
    public string? Agenda { get; set; }
    public string? Prerequisites { get; set; }
    public string? Trainer { get; set; }
    public string? Mode { get; set; }
    public decimal? DurationHours { get; set; }
    public string? ScheduledDate { get; set; }
    public string? ScheduledTime { get; set; }
    public string? Venue { get; set; }
    public int? Seats { get; set; }
    public bool? IsActive { get; set; }
    public bool? IsPublished { get; set; }
}

public sealed class EnrollRequest
{
    public string TrainingId { get; set; } = "";
    public string CandidateName { get; set; } = "";
}

public sealed class UpdateEnrollmentRequest
{
    public string? Status { get; set; }
    public int? FeedbackRating { get; set; }
    public string? FeedbackComments { get; set; }
}

public sealed class CreateSessionRequest
{
    public string TrainingId { get; set; } = "";
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string Trainer { get; set; } = "";
    public string ScheduledDate { get; set; } = "";
    public string ScheduledTime { get; set; } = "";
    public string Venue { get; set; } = "";
    public decimal DurationHours { get; set; } = 1;
}

public sealed class CreateFeedbackRequest
{
    public string EnrollmentId { get; set; } = "";
    public int Rating { get; set; }
    public string Comments { get; set; } = "";
}

public sealed class IssueCertificateRequest
{
    public string EnrollmentId { get; set; } = "";
    public string CertificateNo { get; set; } = "";
}

public sealed partial class TrainingService
{
    private readonly ITrainingStore _store;
    private readonly IAuditWriter _audit;
    private readonly ILogger<TrainingService> _logger;

    public TrainingService(ITrainingStore store, IAuditWriter audit, ILogger<TrainingService> logger)
    {
        _store = store;
        _audit = audit;
        _logger = logger;
    }

    public Task<List<TrainingProgram>> ListProgramsAsync(string tenantId, bool includeInactive = false, CancellationToken cancellationToken = default) =>
        _store.ListProgramsAsync(tenantId, includeInactive, cancellationToken);

    public async Task<TrainingProgram> CreateProgramAsync(HttpContext ctx, ActorInfo actor, CreateTrainingProgramRequest request, CancellationToken cancellationToken = default)
    {
        var title = (request.Title ?? "").Trim();
        var category = (request.Category ?? "").Trim();
        var trainer = (request.Trainer ?? "").Trim();
        var mode = (request.Mode ?? "Online").Trim();
        var venue = (request.Venue ?? "").Trim();
        var description = (request.Description ?? "").Trim();

        if (title.Length < 3 || title.Length > 150)
            throw AppException.BadRequest("VALIDATION_ERROR", "title required (3-150 chars)");
        if (category.Length > 0 && !TrainingValues.Categories.Contains(category, StringComparer.OrdinalIgnoreCase))
            throw AppException.BadRequest("VALIDATION_ERROR", "invalid category");
        if (!TrainingValues.Modes.Contains(mode, StringComparer.OrdinalIgnoreCase))
            throw AppException.BadRequest("VALIDATION_ERROR", "mode must be Online, Classroom or Hybrid");
        if (trainer.Length == 0 || trainer.Length > 80)
            throw AppException.BadRequest("VALIDATION_ERROR", "trainer required (max 80 chars)");
        if (request.Seats < 0 || request.Seats > 100000)
            throw AppException.BadRequest("VALIDATION_ERROR", "seats must be 0-100000");
        if (request.DurationHours <= 0 || request.DurationHours > 500)
            throw AppException.BadRequest("VALIDATION_ERROR", "duration hours must be 0.5-500");

        var tenantId = ctx.GetTenantId();
        var program = new TrainingProgram
        {
            Code = request.Code,
            Title = title,
            Category = category,
            Description = description,
            Agenda = request.Agenda?.Trim(),
            Prerequisites = request.Prerequisites?.Trim(),
            Trainer = trainer,
            Mode = mode,
            DurationHours = request.DurationHours,
            ScheduledDate = request.ScheduledDate,
            ScheduledTime = request.ScheduledTime,
            Venue = venue,
            Seats = request.Seats,
            IsActive = request.IsActive,
            IsPublished = request.IsPublished,
            TenantId = tenantId
        };

        try
        {
            var created = await _store.CreateProgramAsync(program, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Create,
                Entity = "training_programs",
                EntityId = created.Id,
                NewValue = new Dictionary<string, object?>
                {
                    ["code"] = created.Code, ["title"] = created.Title, ["category"] = created.Category,
                    ["mode"] = created.Mode, ["seats"] = created.Seats, ["isPublished"] = created.IsPublished
                }
            }, cancellationToken);
            return created;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create training program");
            throw AppException.Internal("INTERNAL_ERROR", "failed to create training program");
        }
    }

    public async Task<TrainingProgram> UpdateProgramAsync(HttpContext ctx, ActorInfo actor, string id, UpdateTrainingProgramRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        var existing = await _store.GetProgramAsync(id, tenantId, cancellationToken);
        if (existing is null)
            throw AppException.NotFound("TRAINING_NOT_FOUND", "training program not found");

        if (request.Title is not null) { var t = request.Title.Trim(); if (t.Length < 3 || t.Length > 150) throw AppException.BadRequest("VALIDATION_ERROR", "title required (3-150 chars)"); existing.Title = t; }
        if (request.Category is not null) existing.Category = request.Category.Trim();
        if (request.Description is not null) existing.Description = request.Description.Trim();
        if (request.Agenda is not null) existing.Agenda = request.Agenda.Trim();
        if (request.Prerequisites is not null) existing.Prerequisites = request.Prerequisites.Trim();
        if (request.Trainer is not null) { var tr = request.Trainer.Trim(); if (tr.Length == 0 || tr.Length > 80) throw AppException.BadRequest("VALIDATION_ERROR", "trainer required (max 80 chars)"); existing.Trainer = tr; }
        if (request.Mode is not null) { if (!TrainingValues.Modes.Contains(request.Mode, StringComparer.OrdinalIgnoreCase)) throw AppException.BadRequest("VALIDATION_ERROR", "mode must be Online, Classroom or Hybrid"); existing.Mode = request.Mode; }
        if (request.DurationHours is not null) { if (request.DurationHours.Value <= 0 || request.DurationHours.Value > 500) throw AppException.BadRequest("VALIDATION_ERROR", "duration hours must be 0.5-500"); existing.DurationHours = request.DurationHours.Value; }
        if (request.ScheduledDate is not null) existing.ScheduledDate = request.ScheduledDate;
        if (request.ScheduledTime is not null) existing.ScheduledTime = request.ScheduledTime;
        if (request.Venue is not null) existing.Venue = request.Venue.Trim();
        if (request.Seats is not null) { if (request.Seats.Value < 0 || request.Seats.Value > 100000) throw AppException.BadRequest("VALIDATION_ERROR", "seats must be 0-100000"); existing.Seats = request.Seats.Value; }
        if (request.IsActive is not null) existing.IsActive = request.IsActive.Value;
        if (request.IsPublished is not null) existing.IsPublished = request.IsPublished.Value;

        try
        {
            var updated = await _store.UpdateProgramAsync(existing, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Update,
                Entity = "training_programs",
                EntityId = id,
                NewValue = new Dictionary<string, object?> { ["title"] = updated.Title, ["isPublished"] = updated.IsPublished, ["isActive"] = updated.IsActive }
            }, cancellationToken);
            return updated;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update training program {Id}", id);
            throw AppException.Internal("INTERNAL_ERROR", "failed to update training program");
        }
    }

    public async Task DeleteProgramAsync(HttpContext ctx, ActorInfo actor, string id, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        var existing = await _store.GetProgramAsync(id, tenantId, cancellationToken);
        if (existing is null)
            throw AppException.NotFound("TRAINING_NOT_FOUND", "training program not found");

        try
        {
            await _store.SoftDeleteProgramAsync(id, tenantId, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Delete,
                Entity = "training_programs",
                EntityId = id,
                OldValue = new Dictionary<string, object?> { ["code"] = existing.Code, ["title"] = existing.Title },
                Metadata = new Dictionary<string, object?> { ["softDelete"] = true }
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete training program {Id}", id);
            throw AppException.Internal("INTERNAL_ERROR", "failed to delete training program");
        }
    }

    public Task<List<TrainingEnrollment>> ListEnrollmentsAsync(string tenantId, string? trainingId = null, string? userId = null, CancellationToken cancellationToken = default) =>
        _store.ListEnrollmentsAsync(tenantId, trainingId, userId, cancellationToken);

    public Task<List<TrainingProgram>> ListCatalogAsync(string tenantId, bool includeInactive = false, CancellationToken cancellationToken = default) =>
        _store.ListCatalogAsync(tenantId, includeInactive, cancellationToken);

    public Task<TrainingProgram?> GetProgramAsync(string id, string tenantId, CancellationToken cancellationToken = default) =>
        _store.GetProgramAsync(id, tenantId, cancellationToken);

    public async Task<TrainingEnrollment> CreateEnrollmentAsync(HttpContext ctx, ActorInfo actor, EnrollRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.TrainingId))
            throw AppException.BadRequest("VALIDATION_ERROR", "trainingId is required");
        if (string.IsNullOrWhiteSpace(request.CandidateName))
            throw AppException.BadRequest("VALIDATION_ERROR", "candidateName is required");

        var tenantId = ctx.GetTenantId();
        var program = await _store.GetProgramAsync(request.TrainingId, tenantId, cancellationToken);
        if (program is null)
            throw AppException.NotFound("TRAINING_NOT_FOUND", "training program not found");
        if (!program.IsActive)
            throw AppException.BadRequest("TRAINING_NOT_AVAILABLE", "training program is not active");
        if (!program.IsPublished)
            throw AppException.BadRequest("TRAINING_NOT_PUBLISHED", "training program is not published");

        var existing = await _store.EnrollmentExistsAsync(request.TrainingId, actor.Id, tenantId, cancellationToken);
        if (existing)
            throw AppException.Conflict("DUPLICATE_ENROLLMENT", "you are already enrolled in this training");

        var enrolled = await _store.CountEnrollmentsAsync(request.TrainingId, tenantId, cancellationToken);
        if (program.Seats > 0 && enrolled >= program.Seats)
            throw AppException.BadRequest("SEATS_FULL", "no seats left for this training");

        var enrollment = new TrainingEnrollment
        {
            TrainingId = request.TrainingId,
            CandidateName = request.CandidateName.Trim(),
            UserId = actor.Id,
            Status = "enrolled",
            TenantId = tenantId
        };

        try
        {
            var created = await _store.CreateEnrollmentAsync(enrollment, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Create,
                Entity = "training_enrollments",
                EntityId = created.Id,
                NewValue = new Dictionary<string, object?> { ["trainingId"] = created.TrainingId, ["candidateName"] = created.CandidateName, ["status"] = created.Status }
            }, cancellationToken);
            return created;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create training enrollment");
            throw AppException.Internal("INTERNAL_ERROR", "failed to create training enrollment");
        }
    }

    public Task<TrainingEnrollment?> GetEnrollmentAsync(string id, string tenantId, CancellationToken cancellationToken = default) =>
        _store.GetEnrollmentAsync(id, tenantId, cancellationToken);

    public Task<bool> EnrollmentExistsAsync(string trainingId, string userId, string tenantId, CancellationToken cancellationToken = default) =>
        _store.EnrollmentExistsAsync(trainingId, userId, tenantId, cancellationToken);

    public Task<int> CountEnrollmentsAsync(string trainingId, string tenantId, CancellationToken cancellationToken = default) =>
        _store.CountEnrollmentsAsync(trainingId, tenantId, cancellationToken);

    public async Task<TrainingEnrollment> UpdateEnrollmentAsync(HttpContext ctx, ActorInfo actor, string id, UpdateEnrollmentRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        var enrollment = await _store.GetEnrollmentAsync(id, tenantId, cancellationToken);
        if (enrollment is null)
            throw AppException.NotFound("ENROLLMENT_NOT_FOUND", "enrollment not found");

        if (enrollment.UserId != actor.Id && !IsAdminOrTenantAdmin(actor.Role))
            throw AppException.Forbidden("FORBIDDEN_ENROLLMENT", "you can only update your own enrollment");

        if (request.Status is not null)
        {
            var status = request.Status.Trim().ToLowerInvariant();
            if (!TrainingValues.Statuses.Contains(status, StringComparer.OrdinalIgnoreCase))
                throw AppException.BadRequest("VALIDATION_ERROR", "invalid status");
            enrollment.Status = status;
        }
        if (request.FeedbackRating is not null)
        {
            var rating = request.FeedbackRating.Value;
            if (rating < 1 || rating > 5) throw AppException.BadRequest("VALIDATION_ERROR", "feedback rating must be 1-5");
            enrollment.FeedbackRating = rating;
        }
        if (request.FeedbackComments is not null) enrollment.FeedbackComments = request.FeedbackComments.Trim();

        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        if (enrollment.Status == "in_progress" && string.IsNullOrEmpty(enrollment.StartedAt))
        {
            enrollment.StartedAt = nowText;
        }
        if (enrollment.Status == "completed" && string.IsNullOrEmpty(enrollment.CompletedAt))
        {
            enrollment.CompletedAt = nowText;
        }

        try
        {
            var updated = await _store.UpdateEnrollmentAsync(enrollment, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Update,
                Entity = "training_enrollments",
                EntityId = id,
                NewValue = new Dictionary<string, object?> { ["status"] = updated.Status, ["feedbackRating"] = updated.FeedbackRating }
            }, cancellationToken);
            return updated;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update enrollment {Id}", id);
            throw AppException.Internal("INTERNAL_ERROR", "failed to update enrollment");
        }
    }

    public Task<List<TrainingSession>> ListSessionsAsync(string tenantId, string? trainingId = null, CancellationToken cancellationToken = default) =>
        _store.ListSessionsAsync(tenantId, trainingId, cancellationToken);

    public Task<TrainingSession?> GetSessionAsync(string id, string tenantId, CancellationToken cancellationToken = default) =>
        _store.GetSessionAsync(id, tenantId, cancellationToken);

    public async Task<TrainingSession> CreateSessionAsync(HttpContext ctx, ActorInfo actor, CreateSessionRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.TrainingId))
            throw AppException.BadRequest("VALIDATION_ERROR", "trainingId is required");
        if (string.IsNullOrWhiteSpace(request.Title))
            throw AppException.BadRequest("VALIDATION_ERROR", "title is required");
        if (string.IsNullOrWhiteSpace(request.Trainer))
            throw AppException.BadRequest("VALIDATION_ERROR", "trainer is required");
        if (request.Trainer.Length > 80)
            throw AppException.BadRequest("VALIDATION_ERROR", "trainer required (max 80 chars)");

        var tenantId = ctx.GetTenantId();
        var program = await _store.GetProgramAsync(request.TrainingId, tenantId, cancellationToken);
        if (program is null)
            throw AppException.NotFound("TRAINING_NOT_FOUND", "training program not found");

        var session = new TrainingSession
        {
            TrainingId = request.TrainingId,
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            Trainer = request.Trainer.Trim(),
            ScheduledDate = request.ScheduledDate,
            ScheduledTime = request.ScheduledTime,
            Venue = request.Venue,
            DurationHours = request.DurationHours,
            TenantId = tenantId
        };

        try
        {
            var created = await _store.CreateSessionAsync(session, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Create,
                Entity = "training_sessions",
                EntityId = created.Id,
                NewValue = new Dictionary<string, object?> { ["trainingId"] = created.TrainingId, ["title"] = created.Title, ["scheduledDate"] = created.ScheduledDate }
            }, cancellationToken);
            return created;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create training session");
            throw AppException.Internal("INTERNAL_ERROR", "failed to create training session");
        }
    }

    public Task<List<TrainingFeedback>> ListFeedbackAsync(string tenantId, string? enrollmentId = null, CancellationToken cancellationToken = default) =>
        _store.ListFeedbackAsync(tenantId, enrollmentId, cancellationToken);

    public async Task<TrainingFeedback> CreateFeedbackAsync(HttpContext ctx, ActorInfo actor, CreateFeedbackRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.EnrollmentId))
            throw AppException.BadRequest("VALIDATION_ERROR", "enrollmentId is required");
        if (request.Rating < 1 || request.Rating > 5)
            throw AppException.BadRequest("VALIDATION_ERROR", "rating must be 1-5");

        var tenantId = ctx.GetTenantId();
        var enrollment = await _store.GetEnrollmentAsync(request.EnrollmentId, tenantId, cancellationToken);
        if (enrollment is null)
            throw AppException.NotFound("ENROLLMENT_NOT_FOUND", "enrollment not found");

        var feedback = new TrainingFeedback
        {
            EnrollmentId = request.EnrollmentId,
            Rating = request.Rating,
            Comments = request.Comments,
            TenantId = tenantId
        };

        try
        {
            var created = await _store.CreateFeedbackAsync(feedback, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Create,
                Entity = "training_feedback",
                EntityId = created.Id,
                NewValue = new Dictionary<string, object?> { ["enrollmentId"] = created.EnrollmentId, ["rating"] = created.Rating }
            }, cancellationToken);
            return created;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create training feedback");
            throw AppException.Internal("INTERNAL_ERROR", "failed to create training feedback");
        }
    }

    public Task<TrainingCertificate?> GetCertificateAsync(string enrollmentId, string tenantId, CancellationToken cancellationToken = default) =>
        _store.GetCertificateAsync(enrollmentId, tenantId, cancellationToken);

    public async Task<TrainingCertificate> IssueCertificateAsync(HttpContext ctx, ActorInfo actor, IssueCertificateRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.EnrollmentId))
            throw AppException.BadRequest("VALIDATION_ERROR", "enrollmentId is required");
        if (string.IsNullOrWhiteSpace(request.CertificateNo))
            throw AppException.BadRequest("VALIDATION_ERROR", "certificateNo is required");

        var tenantId = ctx.GetTenantId();
        var enrollment = await _store.GetEnrollmentAsync(request.EnrollmentId, tenantId, cancellationToken);
        if (enrollment is null)
            throw AppException.NotFound("ENROLLMENT_NOT_FOUND", "enrollment not found");
        if (enrollment.Status != "completed")
            throw AppException.BadRequest("ENROLLMENT_NOT_COMPLETED", "enrollment must be completed to issue certificate");

        var existing = await _store.GetCertificateAsync(request.EnrollmentId, tenantId, cancellationToken);
        if (existing is not null)
            throw AppException.Conflict("CERTIFICATE_EXISTS", "certificate already issued for this enrollment");

        var certificate = new TrainingCertificate
        {
            EnrollmentId = request.EnrollmentId,
            CertificateNo = request.CertificateNo.Trim(),
            TenantId = tenantId
        };

        try
        {
            var created = await _store.IssueCertificateAsync(certificate, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Create,
                Entity = "training_certificates",
                EntityId = created.Id,
                NewValue = new Dictionary<string, object?> { ["enrollmentId"] = created.EnrollmentId, ["certificateNo"] = created.CertificateNo }
            }, cancellationToken);
            return created;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to issue certificate");
            throw AppException.Internal("INTERNAL_ERROR", "failed to issue certificate");
        }
    }

    private static bool IsAdminOrTenantAdmin(string role) => role is "tenantadmin" or "admin" or "approver";
}