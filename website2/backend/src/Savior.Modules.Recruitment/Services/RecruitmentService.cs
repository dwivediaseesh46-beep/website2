using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Savior.BuildingBlocks.Auditing;
using Savior.BuildingBlocks.Errors;
using Savior.BuildingBlocks.Http;
using Savior.BuildingBlocks.Tenancy;
using Savior.BuildingBlocks.Validation;
using Savior.Modules.CustomFields.Data;
using Savior.Modules.CustomFields.Domain;
using Savior.Modules.CustomFields.Services;
using Savior.Modules.Recruitment.Data;
using Savior.Modules.Recruitment.Domain;

namespace Savior.Modules.Recruitment.Services;

public static class RecruitmentCustomFieldTargets
{
    public const string JobPostForm = "recruitment/job-post";
    public const string CandidateApplyForm = "recruitment/candidate-apply";
}

public sealed class CreateJobPostRequest
{
    public string Title { get; set; } = "";
    public string Department { get; set; } = "";
    public string Locations { get; set; } = "";
    public string Location { get; set; } = "";
    public string EmploymentType { get; set; } = "";
    public string Experience { get; set; } = "";
    public string Description { get; set; } = "";
    public string Responsibilities { get; set; } = "";
    public List<string> RequiredSkills { get; set; } = new();
    public List<string> NiceToHaveSkills { get; set; } = new();
    public string Qualifications { get; set; } = "";
    public int Openings { get; set; } = 1;
    public decimal? SalaryMin { get; set; }
    public decimal? SalaryMax { get; set; }
    public string Currency { get; set; } = "";
    public string Status { get; set; } = "";
    public string? ApplicationDeadline { get; set; }
    public Dictionary<string, string>? CustomFields { get; set; }
}

public sealed class PatchJobPostRequest
{
    public string? Title { get; set; }
    public string? Department { get; set; }
    public string? Locations { get; set; }
    public string? Location { get; set; }
    public string? EmploymentType { get; set; }
    public string? Experience { get; set; }
    public string? Description { get; set; }
    public string? Responsibilities { get; set; }
    public List<string>? RequiredSkills { get; set; }
    public List<string>? NiceToHaveSkills { get; set; }
    public string? Qualifications { get; set; }
    public int? Openings { get; set; }
    public decimal? SalaryMin { get; set; }
    public decimal? SalaryMax { get; set; }
    public string? Currency { get; set; }
    public string? ApplicationDeadline { get; set; }
    public Dictionary<string, string>? CustomFields { get; set; }
}

public sealed class ApplyRequest
{
    public string VacancyId { get; set; } = "";
    public string JobPostId { get; set; } = "";
    public string RoleTitle { get; set; } = "";
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Phone { get; set; } = "";
    public string PreferredCity { get; set; } = "";
    public string Summary { get; set; } = "";
    public string ResumeFileName { get; set; } = "";
    public string ResumeMimeType { get; set; } = "";
    public string ResumeDataUrl { get; set; } = "";
    public string CurrentCompany { get; set; } = "";
    public string CurrentRole { get; set; } = "";
    public decimal? TotalExperienceYears { get; set; }
    public int? NoticePeriodDays { get; set; }
    public string CurrentCtc { get; set; } = "";
    public string ExpectedCtc { get; set; } = "";
    public string LinkedinUrl { get; set; } = "";
    public string CoverNote { get; set; } = "";
    public string Source { get; set; } = "";
    public Dictionary<string, string>? CustomFields { get; set; }
}

public sealed class PatchApplicationRequest
{
    public string? Stage { get; set; }
    public string? Status { get; set; }
    public string? HrNotes { get; set; }
    public string? Remark { get; set; }
    public string? ConfirmedBy { get; set; }
}

public sealed class RecruitmentService
{
    private readonly IJobPostStore _jobs;
    private readonly IApplicationStore _applications;
    private readonly ICustomFieldStore _customFields;
    private readonly IAuditWriter _audit;
    private readonly ILogger<RecruitmentService> _logger;

    public RecruitmentService(
        IJobPostStore jobs,
        IApplicationStore applications,
        ICustomFieldStore customFields,
        IAuditWriter audit,
        ILogger<RecruitmentService> logger)
    {
        _jobs = jobs;
        _applications = applications;
        _customFields = customFields;
        _audit = audit;
        _logger = logger;
    }

    public async Task<List<JobPost>> ListVacanciesAsync(string tenantId, bool openOnly, CancellationToken cancellationToken = default)
    {
        var posts = await _jobs.ListAsync(tenantId, openOnly, cancellationToken);
        foreach (var post in posts)
            post.CustomFields = await LoadCustomValuesAsync(RecruitmentCustomFieldTargets.JobPostForm, post.Id, tenantId, cancellationToken);
        return posts;
    }

    public async Task<JobPost?> GetVacancyAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        var post = await _jobs.GetByIdAsync(id, tenantId, cancellationToken);
        if (post is not null)
            post.CustomFields = await LoadCustomValuesAsync(RecruitmentCustomFieldTargets.JobPostForm, post.Id, tenantId, cancellationToken);
        return post;
    }

    public async Task<JobPost> CreateJobPostAsync(HttpContext ctx, ActorInfo actor, CreateJobPostRequest request, CancellationToken cancellationToken = default)
    {
        var title = (request.Title ?? "").Trim();
        if (title.Length == 0)
            throw AppException.BadRequest("VALIDATION_ERROR", "job title is required");

        var status = string.IsNullOrWhiteSpace(request.Status) ? JobPostStatus.Open : request.Status.Trim().ToLowerInvariant();
        if (!JobPostStatus.IsValid(status))
            throw AppException.BadRequest("VALIDATION_ERROR", $"invalid job status '{status}'");

        var tenantId = ctx.GetTenantId();
        var post = new JobPost
        {
            Code = $"JOB-{DateTime.UtcNow:yyyy}-{(await _jobs.CountAsync(tenantId, cancellationToken) + 1):D4}",
            Title = title,
            Department = (request.Department ?? "").Trim(),
            Locations = FirstNonEmpty(request.Locations, request.Location),
            EmploymentType = string.IsNullOrWhiteSpace(request.EmploymentType) ? "full-time" : request.EmploymentType.Trim(),
            Experience = (request.Experience ?? "").Trim(),
            Description = (request.Description ?? "").Trim(),
            Responsibilities = (request.Responsibilities ?? "").Trim(),
            RequiredSkills = CleanList(request.RequiredSkills),
            NiceToHaveSkills = CleanList(request.NiceToHaveSkills),
            Qualifications = (request.Qualifications ?? "").Trim(),
            Openings = request.Openings < 1 ? 1 : request.Openings,
            SalaryMin = request.SalaryMin,
            SalaryMax = request.SalaryMax,
            Currency = string.IsNullOrWhiteSpace(request.Currency) ? "INR" : request.Currency.Trim(),
            Status = status,
            ApplicationDeadline = request.ApplicationDeadline,
            TenantId = tenantId
        };

        JobPost created;
        try { created = await _jobs.CreateAsync(post, actor.Id, actor.Username, cancellationToken); }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create job post");
            throw AppException.Internal("INTERNAL_ERROR", "failed to create job post");
        }

        await SaveCustomValuesAsync(ctx, RecruitmentCustomFieldTargets.JobPostForm, created.Id, request.CustomFields, actor, cancellationToken);
        created.CustomFields = await LoadCustomValuesAsync(RecruitmentCustomFieldTargets.JobPostForm, created.Id, tenantId, cancellationToken);

        await ctx.AuditFromRequestAsync(_audit, new AuditEntry
        {
            Action = AuditAction.Create,
            Entity = "job_posts",
            EntityId = created.Id,
            NewValue = new Dictionary<string, object?>
            {
                ["code"] = created.Code, ["title"] = created.Title, ["department"] = created.Department, ["status"] = created.Status
            }
        }, cancellationToken);
        _logger.LogInformation("Job post created {Code} {Title}", created.Code, created.Title);
        return created;
    }

    public async Task<JobPost> PatchJobPostAsync(HttpContext ctx, ActorInfo actor, string id, PatchJobPostRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        var existing = await _jobs.GetByIdAsync(id, tenantId, cancellationToken)
            ?? throw AppException.NotFound("JOB_NOT_FOUND", "job post not found");

        if (request.Title is not null)
        {
            var title = request.Title.Trim();
            if (title.Length == 0) throw AppException.BadRequest("VALIDATION_ERROR", "job title is required");
            existing.Title = title;
        }
        if (request.Department is not null) existing.Department = request.Department.Trim();
        var locations = FirstNonEmpty(request.Locations ?? "", request.Location ?? "");
        if (locations.Length > 0) existing.Locations = locations;
        if (request.EmploymentType is not null) existing.EmploymentType = request.EmploymentType.Trim();
        if (request.Experience is not null) existing.Experience = request.Experience.Trim();
        if (request.Description is not null) existing.Description = request.Description.Trim();
        if (request.Responsibilities is not null) existing.Responsibilities = request.Responsibilities.Trim();
        if (request.RequiredSkills is not null) existing.RequiredSkills = CleanList(request.RequiredSkills);
        if (request.NiceToHaveSkills is not null) existing.NiceToHaveSkills = CleanList(request.NiceToHaveSkills);
        if (request.Qualifications is not null) existing.Qualifications = request.Qualifications.Trim();
        if (request.Openings is not null) existing.Openings = request.Openings.Value < 1 ? 1 : request.Openings.Value;
        if (request.SalaryMin is not null) existing.SalaryMin = request.SalaryMin;
        if (request.SalaryMax is not null) existing.SalaryMax = request.SalaryMax;
        if (request.Currency is not null && request.Currency.Trim().Length > 0) existing.Currency = request.Currency.Trim();
        if (request.ApplicationDeadline is not null) existing.ApplicationDeadline = request.ApplicationDeadline;

        JobPost? updated;
        try { updated = await _jobs.UpdateAsync(existing, actor.Id, cancellationToken); }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update job post {Id}", id);
            throw AppException.Internal("INTERNAL_ERROR", "failed to update job post");
        }
        if (updated is null)
            throw AppException.NotFound("JOB_NOT_FOUND", "job post not found");

        await SaveCustomValuesAsync(ctx, RecruitmentCustomFieldTargets.JobPostForm, updated.Id, request.CustomFields, actor, cancellationToken);
        updated.CustomFields = await LoadCustomValuesAsync(RecruitmentCustomFieldTargets.JobPostForm, updated.Id, tenantId, cancellationToken);

        await ctx.AuditFromRequestAsync(_audit, new AuditEntry
        {
            Action = AuditAction.Update,
            Entity = "job_posts",
            EntityId = updated.Id,
            Metadata = new Dictionary<string, object?> { ["via"] = "recruitment job post PATCH" }
        }, cancellationToken);
        return updated;
    }

    public async Task<JobPost> SetJobStatusAsync(HttpContext ctx, ActorInfo actor, string id, string status, CancellationToken cancellationToken = default)
    {
        var normalized = (status ?? "").Trim().ToLowerInvariant();
        if (!JobPostStatus.IsValid(normalized))
            throw AppException.BadRequest("VALIDATION_ERROR", $"invalid job status '{status}'");
        var tenantId = ctx.GetTenantId();
        var existing = await _jobs.GetByIdAsync(id, tenantId, cancellationToken)
            ?? throw AppException.NotFound("JOB_NOT_FOUND", "job post not found");

        try { await _jobs.UpdateStatusAsync(id, normalized, actor.Id, cancellationToken); }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update job status");
            throw AppException.Internal("INTERNAL_ERROR", "failed to update job status");
        }

        var updated = await GetVacancyAsync(id, tenantId, cancellationToken);
        await ctx.AuditFromRequestAsync(_audit, new AuditEntry
        {
            Action = AuditAction.Update,
            Entity = "job_posts",
            EntityId = id,
            OldValue = new Dictionary<string, object?> { ["status"] = existing.Status },
            NewValue = new Dictionary<string, object?> { ["status"] = normalized }
        }, cancellationToken);
        return updated!;
    }

    public async Task DeleteJobPostAsync(HttpContext ctx, ActorInfo actor, string id, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        var existing = await _jobs.GetByIdAsync(id, tenantId, cancellationToken)
            ?? throw AppException.NotFound("JOB_NOT_FOUND", "job post not found");
        try { await _jobs.SoftDeleteAsync(id, actor.Id, cancellationToken); }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete job post");
            throw AppException.Internal("INTERNAL_ERROR", "failed to delete job post");
        }
        await ctx.AuditFromRequestAsync(_audit, new AuditEntry
        {
            Action = AuditAction.Delete,
            Entity = "job_posts",
            EntityId = id,
            OldValue = new Dictionary<string, object?> { ["code"] = existing.Code, ["title"] = existing.Title },
            Metadata = new Dictionary<string, object?> { ["softDelete"] = true }
        }, cancellationToken);
    }

    public async Task<RecruitmentApplication> ApplyAsync(HttpContext ctx, ApplyRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(ctx.Request.Headers["X-Tenant-Id"].FirstOrDefault());
        var jobId = FirstNonEmpty(request.JobPostId, request.VacancyId);
        var job = jobId.Length == 0 ? null : await _jobs.GetByIdAsync(jobId, tenantId, cancellationToken);
        if (job is null)
        {
            if (jobId.Length > 0)
                throw AppException.NotFound("JOB_NOT_FOUND", "job post not found");
            // General-profile application (CareersPage allows applying without a vacancy).
            job = null;
        }
        if (job is not null && job.Status != JobPostStatus.Open)
            throw AppException.BadRequest("VALIDATION_ERROR", "this job post is not accepting applications");

        var fullName = (request.FullName ?? "").Trim();
        var email = InputValidation.SanitizeIdentifier(request.Email);
        if (fullName.Length == 0)
            throw AppException.BadRequest("VALIDATION_ERROR", "full name is required");
        if (!InputValidation.IsValidEmail(email))
            throw AppException.BadRequest("VALIDATION_ERROR", "valid email required");

        if (job is not null)
        {
            var existing = await _applications.FindByJobAndEmailAsync(job.Id, email, tenantId, cancellationToken);
            if (existing is not null)
                throw AppException.Conflict("DUPLICATE_APPLICATION", "an application with this email already exists for this job");
        }

        await ValidateCustomValuesAsync(RecruitmentCustomFieldTargets.CandidateApplyForm, request.CustomFields, tenantId, cancellationToken);

        var application = new RecruitmentApplication
        {
            ApplicationNo = $"APP-{DateTime.UtcNow:yyyy}-{(await _applications.CountAsync(tenantId, cancellationToken) + 1):D5}",
            JobPostId = job?.Id ?? Guid.Empty.ToString(),
            RoleTitle = FirstNonEmpty(request.RoleTitle, job?.Title ?? ""),
            FullName = fullName,
            Email = email,
            Phone = (request.Phone ?? "").Trim(),
            PreferredCity = (request.PreferredCity ?? "").Trim(),
            CurrentCompany = (request.CurrentCompany ?? "").Trim(),
            CurrentRole = (request.CurrentRole ?? "").Trim(),
            TotalExperienceYears = request.TotalExperienceYears,
            NoticePeriodDays = request.NoticePeriodDays,
            CurrentCtc = (request.CurrentCtc ?? "").Trim(),
            ExpectedCtc = (request.ExpectedCtc ?? "").Trim(),
            LinkedinUrl = (request.LinkedinUrl ?? "").Trim(),
            Summary = (request.Summary ?? "").Trim(),
            CoverNote = (request.CoverNote ?? "").Trim(),
            ResumeFileName = (request.ResumeFileName ?? "").Trim(),
            ResumeMimeType = (request.ResumeMimeType ?? "").Trim(),
            ResumeDataUrl = request.ResumeDataUrl ?? "",
            Source = string.IsNullOrWhiteSpace(request.Source) ? "careers" : request.Source.Trim(),
            TenantId = tenantId
        };

        RecruitmentApplication created;
        try { created = await _applications.CreateAsync(application, "candidate", cancellationToken); }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create application");
            throw AppException.Internal("INTERNAL_ERROR", "failed to submit application");
        }

        if (request.CustomFields is { Count: > 0 })
        {
            foreach (var (key, value) in request.CustomFields)
            {
                await _customFields.UpsertValueAsync(new CustomFieldValue
                {
                    FieldKey = key,
                    EntityType = RecruitmentCustomFieldTargets.CandidateApplyForm,
                    EntityId = created.Id,
                    Value = value ?? "",
                    TenantId = tenantId
                }, "candidate", cancellationToken);
            }
        }
        created.CustomFields = await LoadCustomValuesAsync(RecruitmentCustomFieldTargets.CandidateApplyForm, created.Id, tenantId, cancellationToken);

        await ctx.AuditFromRequestAsync(_audit, new AuditEntry
        {
            Action = AuditAction.Create,
            Entity = "recruitment_applications",
            EntityId = created.Id,
            NewValue = new Dictionary<string, object?>
            {
                ["applicationNo"] = created.ApplicationNo, ["email"] = created.Email, ["roleTitle"] = created.RoleTitle
            }
        }, cancellationToken);
        _logger.LogInformation("Application submitted {ApplicationNo} {Email}", created.ApplicationNo, created.Email);
        return created;
    }

    public async Task<List<RecruitmentApplication>> ListApplicationsAsync(string tenantId, string? jobPostId, string? stage, string? search, CancellationToken cancellationToken = default)
    {
        var apps = await _applications.ListAsync(tenantId, jobPostId, stage, search, cancellationToken);
        foreach (var app in apps)
            app.CustomFields = await LoadCustomValuesAsync(RecruitmentCustomFieldTargets.CandidateApplyForm, app.Id, tenantId, cancellationToken);
        return apps;
    }

    public async Task<RecruitmentApplication?> GetApplicationAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        var app = await _applications.GetByIdAsync(id, tenantId, cancellationToken);
        if (app is not null)
            app.CustomFields = await LoadCustomValuesAsync(RecruitmentCustomFieldTargets.CandidateApplyForm, app.Id, tenantId, cancellationToken);
        return app;
    }

    public async Task<RecruitmentApplication> PatchApplicationAsync(HttpContext ctx, ActorInfo actor, string id, PatchApplicationRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        var existing = await _applications.GetByIdAsync(id, tenantId, cancellationToken)
            ?? throw AppException.NotFound("APPLICATION_NOT_FOUND", "application not found");

        var nextStage = FirstNonEmpty(request.Stage ?? "", request.Status ?? "").Trim().ToLowerInvariant();
        var nextHrNotes = request.HrNotes ?? existing.HrNotes;
        var confirmedBy = FirstNonEmpty(request.ConfirmedBy ?? "", actor.Username);
        var remark = (request.Remark ?? "").Trim();

        if (nextStage.Length > 0 && !ApplicationStage.IsValid(nextStage))
            throw AppException.BadRequest("VALIDATION_ERROR", $"invalid stage '{nextStage}'");
        if (nextStage.Length == 0)
        {
            // Notes-only update: persist hrNotes without a stage transition.
            await _applications.UpdateStageAsync(id, existing.Stage, nextHrNotes, existing.ConfirmedBy, actor.Id, cancellationToken);
            var notesOnly = await GetApplicationAsync(id, tenantId, cancellationToken);
            return notesOnly!;
        }

        try
        {
            await _applications.UpdateStageAsync(id, nextStage, nextHrNotes, nextStage == ApplicationStage.Interview || nextStage == ApplicationStage.Hired ? confirmedBy : existing.ConfirmedBy, actor.Id, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update application stage");
            throw AppException.Internal("INTERNAL_ERROR", "failed to update application");
        }

        await _applications.AddStageHistoryAsync(id, existing.Stage, nextStage, actor.Username, remark, tenantId, cancellationToken);
        await ctx.AuditFromRequestAsync(_audit, new AuditEntry
        {
            Action = AuditAction.Update,
            Entity = "recruitment_applications",
            EntityId = id,
            OldValue = new Dictionary<string, object?> { ["stage"] = existing.Stage },
            NewValue = new Dictionary<string, object?> { ["stage"] = nextStage, ["hrNotes"] = nextHrNotes }
        }, cancellationToken);

        var updated = await GetApplicationAsync(id, tenantId, cancellationToken);
        _logger.LogInformation("Application {Id} stage {From} -> {To}", id, existing.Stage, nextStage);
        return updated!;
    }

    public async Task ChangeStageAsync(HttpContext ctx, ActorInfo actor, string applicationId, string toStage, string remark, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        var existing = await _applications.GetByIdAsync(applicationId, tenantId, cancellationToken);
        if (existing is null) return;
        await _applications.UpdateStageAsync(applicationId, toStage, existing.HrNotes, actor.Username, actor.Id, cancellationToken);
        await _applications.AddStageHistoryAsync(applicationId, existing.Stage, toStage, actor.Username, remark, tenantId, cancellationToken);
    }

    public async Task<Dictionary<string, string>> LoadCustomValuesAsync(string target, string entityId, string tenantId, CancellationToken cancellationToken = default)
    {
        var values = await _customFields.ListValuesAsync(target, entityId, tenantId, cancellationToken);
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var value in values)
            result[value.FieldKey] = value.Value;
        return result;
    }

    public async Task ValidateCustomValuesAsync(string target, Dictionary<string, string>? values, string tenantId, CancellationToken cancellationToken = default)
    {
        var defs = (await _customFields.ListDefsAsync(target, tenantId, cancellationToken)).Where(d => d.IsActive).ToList();
        var errors = CustomFieldValueValidator.Validate(defs, values ?? new Dictionary<string, string>());
        if (errors.Count > 0)
            throw AppException.BadRequest("VALIDATION_ERROR", string.Join("; ", errors));
    }

    private async Task SaveCustomValuesAsync(HttpContext ctx, string target, string entityId, Dictionary<string, string>? values, ActorInfo actor, CancellationToken cancellationToken)
    {
        if (values is null || values.Count == 0) return;
        var tenantId = ctx.GetTenantId();
        await ValidateCustomValuesAsync(target, values, tenantId, cancellationToken);
        foreach (var (key, value) in values)
        {
            await _customFields.UpsertValueAsync(new CustomFieldValue
            {
                FieldKey = key,
                EntityType = target,
                EntityId = entityId,
                Value = value ?? "",
                TenantId = tenantId
            }, actor.Id, cancellationToken);
        }
    }

    private static string FirstNonEmpty(params string[] values) =>
        values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v))?.Trim() ?? "";

    private static List<string> CleanList(List<string>? values) =>
        (values ?? new List<string>()).Select(v => (v ?? "").Trim()).Where(v => v.Length > 0).ToList();
}
