using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Savior.BuildingBlocks.Auditing;
using Savior.BuildingBlocks.Authorization;
using Savior.BuildingBlocks.Errors;
using Savior.BuildingBlocks.Http;
using Savior.BuildingBlocks.Validation;
using Savior.Modules.Recruitment.Data;
using Savior.Modules.Recruitment.Domain;

namespace Savior.Modules.Recruitment.Services;

public sealed class ScheduleInterviewRequest
{
    public string ApplicationId { get; set; } = "";
    public string Round { get; set; } = "";
    public string InterviewDate { get; set; } = "";
    public string InterviewTime { get; set; } = "";
    public string InterviewMode { get; set; } = "";
    public string Venue { get; set; } = "";
    public string Notes { get; set; } = "";
    public string PanelNotes { get; set; } = "";
    public int DurationMinutes { get; set; }
    public List<string> Interviewers { get; set; } = new();
}

public sealed class CreateOfferRequest
{
    public string ApplicationId { get; set; } = "";
    public string CandidateName { get; set; } = "";
    public string CandidateEmail { get; set; } = "";
    public string PositionTitle { get; set; } = "";
    public string Department { get; set; } = "";
    public string Location { get; set; } = "";
    public string JoiningDate { get; set; } = "";
    public string OfferValidUntil { get; set; } = "";
    public string CtcAnnual { get; set; } = "";
    public string MonthlyCtc { get; set; } = "";
    public string Terms { get; set; } = "";
    public string HrName { get; set; } = "";
    public string Status { get; set; } = "";
}

public sealed class ConfirmOfferRequest
{
    public string? OfferId { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Phone { get; set; } = "";
    public string IdType { get; set; } = "";
    public string IdNumber { get; set; } = "";
    public string JoiningDate { get; set; } = "";
    public string NoticePeriod { get; set; } = "";
    public string Signature { get; set; } = "";
    public bool AcceptedTerms { get; set; }
    public bool StartDateConfirmed { get; set; }
    public string Notes { get; set; } = "";
}

public sealed class CreateDocumentRequest
{
    public string ApplicationId { get; set; } = "";
    public string DocCategory { get; set; } = "";
    public string Title { get; set; } = "";
    public string FileName { get; set; } = "";
    public string MimeType { get; set; } = "";
    public long FileSizeBytes { get; set; }
    public string FileDataUrl { get; set; } = "";
    public string Notes { get; set; } = "";
}

public sealed class CandidateFileItem
{
    public string Title { get; set; } = "";
    public string FileName { get; set; } = "";
    public string MimeType { get; set; } = "";
    public string DataUrl { get; set; } = "";
    public long FileSizeBytes { get; set; }
}

public sealed class CandidateDocumentsRequest
{
    public string ApplicationId { get; set; } = "";
    public List<CandidateFileItem> Education { get; set; } = new();
    public CandidateFileItem? Pan { get; set; }
    public CandidateFileItem? Dl { get; set; }
    public CandidateFileItem? Photo { get; set; }
    public CandidateFileItem? CancelledCheque { get; set; }
}

public sealed class ResignationRequest
{
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string EmployeeCode { get; set; } = "";
    public string Department { get; set; } = "";
    public string LastWorkingDay { get; set; } = "";
    public string Reason { get; set; } = "";
    public string Notes { get; set; } = "";
}

public sealed class InterviewOfferService
{
    private readonly IInterviewOfferStore _store;
    private readonly IApplicationStore _applications;
    private readonly RecruitmentService _recruitment;
    private readonly IAuditWriter _audit;
    private readonly ILogger<InterviewOfferService> _logger;

    public InterviewOfferService(
        IInterviewOfferStore store,
        IApplicationStore applications,
        RecruitmentService recruitment,
        IAuditWriter audit,
        ILogger<InterviewOfferService> logger)
    {
        _store = store;
        _applications = applications;
        _recruitment = recruitment;
        _audit = audit;
        _logger = logger;
    }

    public Task<List<RecruitmentInterview>> ListInterviewsAsync(string tenantId, string? applicationId, CancellationToken cancellationToken = default) =>
        _store.ListInterviewsAsync(tenantId, applicationId, cancellationToken);

    public async Task<RecruitmentInterview> ScheduleAsync(HttpContext ctx, ActorInfo actor, ScheduleInterviewRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        var application = await _applications.GetByIdAsync(request.ApplicationId ?? "", tenantId, cancellationToken)
            ?? throw AppException.NotFound("APPLICATION_NOT_FOUND", "application not found");
        EnsureCanAccess(actor, application);

        var dateText = string.IsNullOrWhiteSpace(request.InterviewDate)
            ? DateTime.UtcNow.AddDays(1).ToString("yyyy-MM-dd")
            : request.InterviewDate.Trim();
        var timeText = string.IsNullOrWhiteSpace(request.InterviewTime) ? "10:00" : request.InterviewTime.Trim();
        if (!DateTime.TryParse($"{dateText}T{timeText}:00", System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal, out var when))
            throw AppException.BadRequest("VALIDATION_ERROR", "invalid interview date/time");

        var interview = new RecruitmentInterview
        {
            ApplicationId = application.Id,
            JobPostId = string.IsNullOrEmpty(application.JobPostId) ? null : application.JobPostId,
            Round = string.IsNullOrWhiteSpace(request.Round) ? "hr" : request.Round.Trim(),
            InterviewDate = dateText,
            InterviewTime = timeText,
            ScheduledAt = when.ToString("yyyy-MM-ddTHH:mm:ssZ"),
            DurationMinutes = request.DurationMinutes < 1 ? 60 : request.DurationMinutes,
            InterviewMode = string.IsNullOrWhiteSpace(request.InterviewMode) ? "In-Person (Okhla HQ)" : request.InterviewMode.Trim(),
            Venue = (request.Venue ?? "").Trim(),
            Interviewers = request.Interviewers ?? new List<string>(),
            PanelNotes = FirstNonEmpty(request.PanelNotes, request.Notes),
            Status = "scheduled",
            Outcome = "pending",
            TenantId = tenantId
        };

        RecruitmentInterview created;
        try { created = await _store.CreateInterviewAsync(interview, actor.Id, cancellationToken); }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to schedule interview");
            throw AppException.Internal("INTERNAL_ERROR", "failed to schedule interview");
        }

        if (application.Stage is not (ApplicationStage.Hired or ApplicationStage.Rejected or ApplicationStage.Withdrawn))
            await _recruitment.ChangeStageAsync(ctx, actor, application.Id, ApplicationStage.Interview, $"Interview scheduled ({created.Round})", cancellationToken);

        await ctx.AuditFromRequestAsync(_audit, new AuditEntry
        {
            Action = AuditAction.Create,
            Entity = "recruitment_interviews",
            EntityId = created.Id,
            NewValue = new Dictionary<string, object?>
            {
                ["applicationId"] = created.ApplicationId, ["round"] = created.Round, ["scheduledAt"] = created.ScheduledAt
            }
        }, cancellationToken);
        _logger.LogInformation("Interview scheduled {Id} for application {ApplicationId}", created.Id, created.ApplicationId);
        return created;
    }

    public Task<List<RecruitmentOffer>> ListOffersAsync(string tenantId, CancellationToken cancellationToken = default) =>
        _store.ListOffersAsync(tenantId, cancellationToken);

    public async Task<RecruitmentOffer> CreateOfferAsync(HttpContext ctx, ActorInfo actor, CreateOfferRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        var application = await _applications.GetByIdAsync(request.ApplicationId ?? "", tenantId, cancellationToken)
            ?? throw AppException.NotFound("APPLICATION_NOT_FOUND", "application not found");

        var status = string.IsNullOrWhiteSpace(request.Status) ? "sent" : request.Status.Trim().ToLowerInvariant();
        if (status is not ("draft" or "sent"))
            throw AppException.BadRequest("VALIDATION_ERROR", $"invalid offer status '{status}'");

        var offer = new RecruitmentOffer
        {
            ApplicationId = application.Id,
            JobPostId = string.IsNullOrEmpty(application.JobPostId) ? null : application.JobPostId,
            CandidateName = FirstNonEmpty(request.CandidateName, application.FullName),
            CandidateEmail = InputValidation.SanitizeIdentifier(FirstNonEmpty(request.CandidateEmail, application.Email)),
            PositionTitle = FirstNonEmpty(request.PositionTitle, application.RoleTitle),
            Department = (request.Department ?? "").Trim(),
            Location = (request.Location ?? "").Trim(),
            JoiningDate = EmptyToNull(request.JoiningDate),
            OfferValidUntil = EmptyToNull(request.OfferValidUntil),
            CtcAnnual = (request.CtcAnnual ?? "").Trim(),
            MonthlyCtc = (request.MonthlyCtc ?? "").Trim(),
            Terms = (request.Terms ?? "").Trim(),
            HrName = FirstNonEmpty(request.HrName, actor.Username),
            Status = status,
            TenantId = tenantId
        };

        RecruitmentOffer created;
        try { created = await _store.CreateOfferAsync(offer, actor.Id, cancellationToken); }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create offer");
            throw AppException.Internal("INTERNAL_ERROR", "failed to create offer");
        }

        await _recruitment.ChangeStageAsync(ctx, actor, application.Id, ApplicationStage.Offer, "Offer issued", cancellationToken);
        await ctx.AuditFromRequestAsync(_audit, new AuditEntry
        {
            Action = AuditAction.Create,
            Entity = "recruitment_offers",
            EntityId = created.Id,
            NewValue = new Dictionary<string, object?>
            {
                ["applicationId"] = created.ApplicationId, ["candidateEmail"] = created.CandidateEmail, ["status"] = created.Status
            }
        }, cancellationToken);
        return created;
    }

    public async Task<RecruitmentOffer?> GetMyOfferAsync(string email, string tenantId, CancellationToken cancellationToken = default) =>
        await _store.GetLatestOfferByEmailAsync(email, tenantId, cancellationToken);

    public async Task<RecruitmentOffer> ConfirmOfferAsync(HttpContext ctx, ActorInfo? actor, ConfirmOfferRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = actor?.TenantId ?? TenantContextDefault(ctx);
        var email = InputValidation.SanitizeIdentifier(request.Email);

        RecruitmentOffer? offer = null;
        if (!string.IsNullOrWhiteSpace(request.OfferId))
            offer = await _store.GetOfferByIdAsync(request.OfferId, tenantId, cancellationToken);
        if (offer is null && email.Length > 0)
            offer = await _store.GetLatestOfferByEmailAsync(email, tenantId, cancellationToken);
        if (offer is null)
            throw AppException.NotFound("OFFER_NOT_FOUND", "offer not found");
        if (email.Length > 0 && !string.Equals(email, offer.CandidateEmail, StringComparison.OrdinalIgnoreCase))
            throw AppException.BadRequest("VALIDATION_ERROR", "email does not match the offer recipient");
        if (offer.Status is "accepted" or "declined")
            throw AppException.Conflict("OFFER_ALREADY_RESPONDED", "this offer has already been responded to");

        offer.CandidateName = FirstNonEmpty(request.FullName, offer.CandidateName);
        offer.CandidatePhone = (request.Phone ?? "").Trim();
        offer.IdType = (request.IdType ?? "").Trim();
        offer.IdNumber = (request.IdNumber ?? "").Trim();
        offer.NoticePeriod = (request.NoticePeriod ?? "").Trim();
        offer.Signature = (request.Signature ?? "").Trim();
        offer.AcceptedTerms = request.AcceptedTerms;
        offer.StartDateConfirmed = request.StartDateConfirmed;
        offer.Notes = (request.Notes ?? "").Trim();
        offer.Status = request.AcceptedTerms ? "accepted" : "declined";
        if (!string.IsNullOrWhiteSpace(request.JoiningDate)) offer.JoiningDate = request.JoiningDate.Trim();

        try { await _store.UpdateOfferResponseAsync(offer, actor?.Id ?? "candidate", cancellationToken); }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to confirm offer");
            throw AppException.Internal("INTERNAL_ERROR", "failed to confirm offer");
        }

        var application = await _applications.GetByIdAsync(offer.ApplicationId, tenantId, cancellationToken);
        if (application is not null)
        {
            var toStage = request.AcceptedTerms ? ApplicationStage.Hired : ApplicationStage.Rejected;
            await _applications.UpdateStageAsync(application.Id, toStage, application.HrNotes, application.FullName, actor?.Id ?? "candidate", cancellationToken);
            await _applications.AddStageHistoryAsync(application.Id, application.Stage, toStage, offer.CandidateName, "Offer confirmation", tenantId, cancellationToken);
        }

        await ctx.AuditFromRequestAsync(_audit, new AuditEntry
        {
            Action = request.AcceptedTerms ? AuditAction.Approve : AuditAction.Reject,
            Entity = "recruitment_offers",
            EntityId = offer.Id,
            NewValue = new Dictionary<string, object?> { ["status"] = offer.Status, ["signature"] = offer.Signature }
        }, cancellationToken);
        return offer;
    }

    public async Task<RecruitmentDocument> CreateDocumentAsync(HttpContext ctx, ActorInfo actor, CreateDocumentRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        var application = await _applications.GetByIdAsync(request.ApplicationId ?? "", tenantId, cancellationToken)
            ?? throw AppException.NotFound("APPLICATION_NOT_FOUND", "application not found");
        EnsureCanAccess(actor, application);

        var doc = new RecruitmentDocument
        {
            ApplicationId = application.Id,
            DocCategory = string.IsNullOrWhiteSpace(request.DocCategory) ? "other" : request.DocCategory.Trim(),
            Title = FirstNonEmpty(request.Title, request.FileName),
            FileName = (request.FileName ?? "").Trim(),
            MimeType = (request.MimeType ?? "").Trim(),
            FileSizeBytes = request.FileSizeBytes,
            FileDataUrl = request.FileDataUrl ?? "",
            Notes = (request.Notes ?? "").Trim(),
            UploadedBy = actor.Username,
            UploadedByType = AdminAuthorizer.IsAdminOrTenantAdmin(actor.Role) ? "hr" : "candidate",
            TenantId = tenantId
        };

        RecruitmentDocument created;
        try { created = await _store.CreateDocumentAsync(doc, actor.Id, cancellationToken); }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to upload document");
            throw AppException.Internal("INTERNAL_ERROR", "failed to upload document");
        }

        await ctx.LogDocumentActivityAsync(_audit, AuditAction.Upload, created.FileName, "recruitment_documents", created.Id,
            (int)Math.Min(created.FileSizeBytes, int.MaxValue), cancellationToken);
        return created;
    }

    public async Task<List<RecruitmentDocument>> UploadCandidateDocumentsAsync(HttpContext ctx, ActorInfo actor, CandidateDocumentsRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        var application = await _applications.GetByIdAsync(request.ApplicationId ?? "", tenantId, cancellationToken)
            ?? throw AppException.NotFound("APPLICATION_NOT_FOUND", "application not found");
        EnsureCanAccess(actor, application);

        var created = new List<RecruitmentDocument>();
        void AddSingle(string category, CandidateFileItem? item)
        {
            if (item is null || string.IsNullOrWhiteSpace(item.DataUrl)) return;
            created.Add(new RecruitmentDocument
            {
                ApplicationId = application.Id,
                DocCategory = category,
                Title = FirstNonEmpty(item.Title, item.FileName),
                FileName = (item.FileName ?? "").Trim(),
                MimeType = (item.MimeType ?? "").Trim(),
                FileSizeBytes = item.FileSizeBytes,
                FileDataUrl = item.DataUrl ?? "",
                UploadedBy = actor.Username,
                UploadedByType = AdminAuthorizer.IsAdminOrTenantAdmin(actor.Role) ? "hr" : "candidate",
                TenantId = tenantId
            });
        }

        foreach (var item in request.Education ?? new List<CandidateFileItem>())
            AddSingle("education", item);
        AddSingle("pan", request.Pan);
        AddSingle("dl", request.Dl);
        AddSingle("photo", request.Photo);
        AddSingle("cancelled_cheque", request.CancelledCheque);

        var saved = new List<RecruitmentDocument>();
        foreach (var doc in created)
        {
            try { saved.Add(await _store.CreateDocumentAsync(doc, actor.Id, cancellationToken)); }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to upload candidate document");
                throw AppException.Internal("INTERNAL_ERROR", "failed to upload document");
            }
        }
        return saved;
    }

    public Task<List<RecruitmentDocument>> ListDocumentsAsync(string tenantId, string? applicationId, CancellationToken cancellationToken = default) =>
        _store.ListDocumentsAsync(tenantId, applicationId, cancellationToken);

    public async Task DeleteDocumentAsync(HttpContext ctx, ActorInfo? actor, string id, CancellationToken cancellationToken = default)
    {
        var tenantId = actor?.TenantId ?? TenantContextDefault(ctx);
        var doc = await _store.GetDocumentAsync(id, tenantId, cancellationToken)
            ?? throw AppException.NotFound("DOCUMENT_NOT_FOUND", "document not found");
        if (actor is not null)
        {
            var application = await _applications.GetByIdAsync(doc.ApplicationId, tenantId, cancellationToken);
            if (application is not null) EnsureCanAccess(actor, application);
        }
        await _store.SoftDeleteDocumentAsync(id, actor?.Id ?? "candidate", cancellationToken);
    }

    public async Task<string> SubmitResignationAsync(HttpContext ctx, ActorInfo? actor, ResignationRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = actor?.TenantId ?? TenantContextDefault(ctx);
        var email = InputValidation.SanitizeIdentifier(request.Email);
        if ((request.FullName ?? "").Trim().Length == 0)
            throw AppException.BadRequest("VALIDATION_ERROR", "full name is required");
        if (!InputValidation.IsValidEmail(email))
            throw AppException.BadRequest("VALIDATION_ERROR", "valid email required");

        var id = await _store.CreateResignationAsync(request.FullName.Trim(), email, (request.EmployeeCode ?? "").Trim(),
            (request.Department ?? "").Trim(), EmptyToNull(request.LastWorkingDay), (request.Reason ?? "").Trim(),
            (request.Notes ?? "").Trim(), tenantId, actor?.Id ?? "candidate", cancellationToken);

        await ctx.AuditFromRequestAsync(_audit, new AuditEntry
        {
            Action = AuditAction.Create,
            Entity = "recruitment_resignations",
            EntityId = id,
            NewValue = new Dictionary<string, object?> { ["email"] = email, ["employeeCode"] = (request.EmployeeCode ?? "").Trim() }
        }, cancellationToken);
        return id;
    }

    public static void EnsureCanAccess(ActorInfo actor, RecruitmentApplication application)
    {
        if (AdminAuthorizer.IsAdminOrTenantAdmin(actor.Role)) return;
        if (!string.IsNullOrEmpty(actor.Email) &&
            string.Equals(actor.Email, application.Email, StringComparison.OrdinalIgnoreCase)) return;
        if (!string.IsNullOrEmpty(actor.Username) &&
            string.Equals(actor.Username, application.CandidateUsername, StringComparison.OrdinalIgnoreCase)) return;
        throw AppException.Forbidden("FORBIDDEN", "you do not have access to this application");
    }

    private static string TenantContextDefault(HttpContext ctx) =>
        Savior.BuildingBlocks.Tenancy.TenantContext.TenantOrDefault(ctx.Request.Headers["X-Tenant-Id"].FirstOrDefault());

    private static string FirstNonEmpty(params string[] values) =>
        values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v))?.Trim() ?? "";

    private static string? EmptyToNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
