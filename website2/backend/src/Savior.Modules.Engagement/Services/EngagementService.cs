using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Savior.BuildingBlocks.Auditing;
using Savior.BuildingBlocks.Common;
using Savior.BuildingBlocks.Errors;
using Savior.BuildingBlocks.Http;
using Savior.Modules.Engagement.Data;
using Savior.Modules.Engagement.Domain;

namespace Savior.Modules.Engagement.Services;

// ==================== REQUEST DTOs ====================
public sealed class CreateSurveyRequest
{
    public string Code { get; set; } = "";
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string SurveyType { get; set; } = "engagement";
    public bool IsAnonymous { get; set; } = false;
    public bool AllowMultipleResponses { get; set; } = false;
    public string? StartDate { get; set; }
    public string? EndDate { get; set; }
    public string TargetAudienceJson { get; set; } = "[]";
}

public sealed class UpdateSurveyRequest
{
    public string? Code { get; set; }
    public string? Title { get; set; }
    public string? Description { get; set; }
    public string? SurveyType { get; set; }
    public bool? IsAnonymous { get; set; }
    public bool? AllowMultipleResponses { get; set; }
    public string? StartDate { get; set; }
    public string? EndDate { get; set; }
    public string? TargetAudienceJson { get; set; }
    public string? Status { get; set; }
}

public sealed class CreateSurveySectionRequest
{
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public int SortOrder { get; set; } = 0;
    public bool IsRequired { get; set; } = false;
}

public sealed class UpdateSurveySectionRequest
{
    public string? Title { get; set; }
    public string? Description { get; set; }
    public int? SortOrder { get; set; }
    public bool? IsRequired { get; set; }
}

public sealed class CreateSurveyQuestionRequest
{
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string QuestionType { get; set; } = "text";
    public string OptionsJson { get; set; } = "[]";
    public bool IsRequired { get; set; } = false;
    public decimal? MinValue { get; set; }
    public decimal? MaxValue { get; set; }
    public int SortOrder { get; set; } = 0;
    public decimal Weight { get; set; } = 1.0m;
}

public sealed class UpdateSurveyQuestionRequest
{
    public string? Title { get; set; }
    public string? Description { get; set; }
    public string? QuestionType { get; set; }
    public string? OptionsJson { get; set; }
    public bool? IsRequired { get; set; }
    public decimal? MinValue { get; set; }
    public decimal? MaxValue { get; set; }
    public int? SortOrder { get; set; }
    public decimal? Weight { get; set; }
}

public sealed class CreateSurveyResponseRequest
{
    public string RespondentName { get; set; } = "";
    public string Status { get; set; } = "started";
    public string? SubmittedAt { get; set; }
}

public sealed class UpdateSurveyResponseRequest
{
    public string? RespondentName { get; set; }
    public string? Status { get; set; }
    public string? SubmittedAt { get; set; }
}

public sealed class CreateSurveyAnswerRequest
{
    public string QuestionId { get; set; } = "";
    public string AnswerText { get; set; } = "";
    public decimal? AnswerValue { get; set; }
    public string SelectedOptionIdsJson { get; set; } = "[]";
}

public sealed class CreatePollRequest
{
    public string Code { get; set; } = "";
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string PollType { get; set; } = "single";
    public string? StartDate { get; set; }
    public string? EndDate { get; set; }
    public bool AllowAnonymous { get; set; } = false;
    public bool AllowVoteChange { get; set; } = false;
    public int MaxVotesPerUser { get; set; } = 1;
    public string TargetAudienceJson { get; set; } = "[]";
}

public sealed class UpdatePollRequest
{
    public string? Code { get; set; }
    public string? Title { get; set; }
    public string? Description { get; set; }
    public string? PollType { get; set; }
    public string? Status { get; set; }
    public string? StartDate { get; set; }
    public string? EndDate { get; set; }
    public bool? AllowAnonymous { get; set; }
    public bool? AllowVoteChange { get; set; }
    public int? MaxVotesPerUser { get; set; }
    public string? TargetAudienceJson { get; set; }
}

public sealed class CreatePollOptionRequest
{
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public int SortOrder { get; set; } = 0;
    public string Color { get; set; } = "";
}

public sealed class UpdatePollOptionRequest
{
    public string? Title { get; set; }
    public string? Description { get; set; }
    public int? SortOrder { get; set; }
    public string? Color { get; set; }
}

public sealed class CreatePollVoteRequest
{
    public string OptionId { get; set; } = "";
    public string? VoterId { get; set; }
    public string VoterIp { get; set; } = "";
}

public sealed class CreateRewardRequest
{
    public string Code { get; set; } = "";
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string Category { get; set; } = "merchandise";
    public int CostPoints { get; set; } = 0;
    public int StockQuantity { get; set; } = 0;
    public bool IsActive { get; set; } = true;
    public string? StartDate { get; set; }
    public string? EndDate { get; set; }
    public string ImageUrl { get; set; } = "";
    public string Terms { get; set; } = "";
}

public sealed class UpdateRewardRequest
{
    public string? Code { get; set; }
    public string? Title { get; set; }
    public string? Description { get; set; }
    public string? Category { get; set; }
    public int? CostPoints { get; set; }
    public int? StockQuantity { get; set; }
    public bool? IsActive { get; set; }
    public string? StartDate { get; set; }
    public string? EndDate { get; set; }
    public string? ImageUrl { get; set; }
    public string? Terms { get; set; }
}

public sealed class CreateRecognitionRequest
{
    public string Code { get; set; } = "";
    public string Title { get; set; } = "";
    public string Message { get; set; } = "";
    public string RecognitionType { get; set; } = "kudos";
    public string ToUserId { get; set; } = "";
    public string ToUserName { get; set; } = "";
    public int PointsAwarded { get; set; } = 0;
    public string? BadgeId { get; set; }
    public string Visibility { get; set; } = "public";
}

public sealed class CreatePointsTransactionRequest
{
    public string UserId { get; set; } = "";
    public string Type { get; set; } = "earn";
    public int Amount { get; set; } = 0;
    public string ReferenceType { get; set; } = "";
    public string ReferenceId { get; set; } = "";
    public string Description { get; set; } = "";
    public int BalanceAfter { get; set; } = 0;
}

public sealed class CreateRedemptionRequest
{
    public string UserId { get; set; } = "";
    public string RewardId { get; set; } = "";
    public int CostPoints { get; set; } = 0;
    public string TrackingNumber { get; set; } = "";
    public string Notes { get; set; } = "";
}

public sealed class UpdateRedemptionRequest
{
    public string? Status { get; set; }
    public string? ApprovedByName { get; set; }
    public string? ApprovedAt { get; set; }
    public string? FulfilledAt { get; set; }
    public string? TrackingNumber { get; set; }
    public string? Notes { get; set; }
}

public sealed class CreateBadgeRequest
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string ImageUrl { get; set; } = "";
    public string Criteria { get; set; } = "";
    public int PointsValue { get; set; } = 0;
    public bool IsActive { get; set; } = true;
}

public sealed class UpdateBadgeRequest
{
    public string? Code { get; set; }
    public string? Name { get; set; }
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }
    public string? Criteria { get; set; }
    public int? PointsValue { get; set; }
    public bool? IsActive { get; set; }
}

public sealed class CreateTicketRequest
{
    public string TicketNumber { get; set; } = "";
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string Category { get; set; } = "other";
    public string Priority { get; set; } = "medium";
    public string RequesterName { get; set; } = "";
    public string RequesterEmail { get; set; } = "";
    public string? AssigneeId { get; set; }
    public string AssigneeName { get; set; } = "";
    public string Department { get; set; } = "";
    public string Location { get; set; } = "";
    public string? SlaDueAt { get; set; }
}

public sealed class UpdateTicketRequest
{
    public string? Title { get; set; }
    public string? Description { get; set; }
    public string? Category { get; set; }
    public string? Priority { get; set; }
    public string? Status { get; set; }
    public string? AssigneeId { get; set; }
    public string? AssigneeName { get; set; }
    public string? Department { get; set; }
    public string? Location { get; set; }
    public string? SlaDueAt { get; set; }
    public string? FirstResponseAt { get; set; }
    public string? ResolvedAt { get; set; }
    public string? ClosedAt { get; set; }
    public int? SatisfactionRating { get; set; }
    public string? SatisfactionComment { get; set; }
}

public sealed class CreateTicketCommentRequest
{
    public string Body { get; set; } = "";
    public string CommentType { get; set; } = "public";
}

public sealed class UpdateTicketCommentRequest
{
    public string? Body { get; set; }
    public bool? IsEdited { get; set; }
}

public sealed class CreateTicketAssignmentRequest
{
    public string AssignedToId { get; set; } = "";
    public string AssignedToName { get; set; } = "";
    public string Reason { get; set; } = "";
}

public sealed class CreateTicketEscalationRequest
{
    public string EscalatedToId { get; set; } = "";
    public string EscalatedToName { get; set; } = "";
    public string Reason { get; set; } = "";
}

public sealed class CreateSlaPolicyRequest
{
    public string Name { get; set; } = "";
    public string Category { get; set; } = "other";
    public string Priority { get; set; } = "medium";
    public int ResponseTimeHours { get; set; } = 24;
    public int ResolutionTimeHours { get; set; } = 72;
    public bool IsActive { get; set; } = true;
}

public sealed class UpdateSlaPolicyRequest
{
    public string? Name { get; set; }
    public string? Category { get; set; }
    public string? Priority { get; set; }
    public int? ResponseTimeHours { get; set; }
    public int? ResolutionTimeHours { get; set; }
    public bool? IsActive { get; set; }
}

// ==================== SERVICE ====================
public sealed partial class EngagementService
{
    private readonly IEngagementStore _store;
    private readonly IAuditWriter _audit;
    private readonly ILogger<EngagementService> _logger;

    public EngagementService(IEngagementStore store, IAuditWriter audit, ILogger<EngagementService> logger)
    {
        _store = store;
        _audit = audit;
        _logger = logger;
    }

    // ==================== SURVEYS ====================
    public Task<List<SurveyTemplate>> ListSurveysAsync(string tenantId, bool includeInactive = false, CancellationToken cancellationToken = default) =>
        _store.ListSurveysAsync(tenantId, includeInactive, cancellationToken);

    public Task<SurveyTemplate?> GetSurveyAsync(string id, string tenantId, CancellationToken cancellationToken = default) =>
        _store.GetSurveyAsync(id, tenantId, cancellationToken);

    public async Task<SurveyTemplate> CreateSurveyAsync(HttpContext ctx, ActorInfo actor, CreateSurveyRequest request, CancellationToken cancellationToken = default)
    {
        var code = (request.Code ?? "").Trim().ToLowerInvariant();
        var title = (request.Title ?? "").Trim();
        var description = (request.Description ?? "").Trim();
        var surveyType = (request.SurveyType ?? "engagement").Trim();

        if (code.Length == 0 || code.Length > 60)
            throw AppException.BadRequest("VALIDATION_ERROR", "code required (max 60 chars)");
        if (!System.Text.RegularExpressions.Regex.IsMatch(code, @"^[a-z][a-z0-9_]*$"))
            throw AppException.BadRequest("VALIDATION_ERROR", "code must start with a letter; lowercase letters, digits, underscore");
        if (title.Length == 0 || title.Length > 200)
            throw AppException.BadRequest("VALIDATION_ERROR", "title required (max 200 chars)");
        if (description.Length > 1000)
            throw AppException.BadRequest("VALIDATION_ERROR", "description too long (max 1000 chars)");
        if (!EngagementValues.SurveyTypes.Contains(surveyType))
            throw AppException.BadRequest("VALIDATION_ERROR", "invalid survey type");

        var tenantId = ctx.GetTenantId();
        var existing = (await _store.ListSurveysAsync(tenantId, true, cancellationToken))
            .FirstOrDefault(s => s.Code.Equals(code, StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
            throw AppException.Conflict("DUPLICATE_SURVEY", "a survey with this code already exists");

        var survey = new SurveyTemplate
        {
            Code = code,
            Title = title,
            Description = description,
            SurveyType = surveyType,
            Status = "draft",
            IsAnonymous = request.IsAnonymous,
            AllowMultipleResponses = request.AllowMultipleResponses,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            TargetAudienceJson = request.TargetAudienceJson,
            TenantId = tenantId
        };

        try
        {
            var created = await _store.CreateSurveyAsync(survey, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Create,
                Entity = "engagement_surveys",
                EntityId = created.Id,
                NewValue = new Dictionary<string, object?>
                {
                    ["code"] = created.Code, ["title"] = created.Title, ["surveyType"] = created.SurveyType,
                    ["status"] = created.Status, ["isAnonymous"] = created.IsAnonymous
                }
            }, cancellationToken);
            return created;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create survey");
            throw AppException.Internal("INTERNAL_ERROR", "failed to create survey");
        }
    }

    public async Task<SurveyTemplate> UpdateSurveyAsync(HttpContext ctx, ActorInfo actor, string id, UpdateSurveyRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        var existing = await _store.GetSurveyAsync(id, tenantId, cancellationToken);
        if (existing is null)
            throw AppException.NotFound("SURVEY_NOT_FOUND", "survey not found");

        if (request.Code is not null)
        {
            var code = request.Code.Trim().ToLowerInvariant();
            if (!System.Text.RegularExpressions.Regex.IsMatch(code, @"^[a-z][a-z0-9_]*$"))
                throw AppException.BadRequest("VALIDATION_ERROR", "code must start with a letter; lowercase letters, digits, underscore");
            existing.Code = code;
        }
        if (request.Title is not null) { var t = request.Title.Trim(); if (t.Length == 0 || t.Length > 200) throw AppException.BadRequest("VALIDATION_ERROR", "title required (max 200 chars)"); existing.Title = t; }
        if (request.Description is not null) { if (request.Description.Length > 1000) throw AppException.BadRequest("VALIDATION_ERROR", "description too long"); existing.Description = request.Description.Trim(); }
        if (request.SurveyType is not null) { if (!EngagementValues.SurveyTypes.Contains(request.SurveyType)) throw AppException.BadRequest("VALIDATION_ERROR", "invalid survey type"); existing.SurveyType = request.SurveyType; }
        if (request.IsAnonymous is not null) existing.IsAnonymous = request.IsAnonymous.Value;
        if (request.AllowMultipleResponses is not null) existing.AllowMultipleResponses = request.AllowMultipleResponses.Value;
        if (request.StartDate is not null) existing.StartDate = request.StartDate;
        if (request.EndDate is not null) existing.EndDate = request.EndDate;
        if (request.TargetAudienceJson is not null) existing.TargetAudienceJson = request.TargetAudienceJson;
        if (request.Status is not null) { if (!EngagementValues.SurveyStatuses.Contains(request.Status)) throw AppException.BadRequest("VALIDATION_ERROR", "invalid status"); existing.Status = request.Status; }

        try
        {
            var updated = await _store.UpdateSurveyAsync(existing, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Update,
                Entity = "engagement_surveys",
                EntityId = id,
                NewValue = new Dictionary<string, object?> { ["code"] = updated.Code, ["title"] = updated.Title, ["status"] = updated.Status }
            }, cancellationToken);
            return updated;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update survey {Id}", id);
            throw AppException.Internal("INTERNAL_ERROR", "failed to update survey");
        }
    }

    public async Task DeleteSurveyAsync(HttpContext ctx, ActorInfo actor, string id, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        var existing = await _store.GetSurveyAsync(id, tenantId, cancellationToken);
        if (existing is null)
            throw AppException.NotFound("SURVEY_NOT_FOUND", "survey not found");

        try
        {
            await _store.SoftDeleteSurveyAsync(id, tenantId, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Delete,
                Entity = "engagement_surveys",
                EntityId = id,
                OldValue = new Dictionary<string, object?> { ["code"] = existing.Code, ["title"] = existing.Title },
                Metadata = new Dictionary<string, object?> { ["softDelete"] = true }
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete survey {Id}", id);
            throw AppException.Internal("INTERNAL_ERROR", "failed to delete survey");
        }
    }

    // ==================== SURVEY SECTIONS ====================
    public Task<List<SurveySection>> ListSurveySectionsAsync(string surveyId, string tenantId, CancellationToken cancellationToken = default) =>
        _store.ListSurveySectionsAsync(surveyId, tenantId, cancellationToken);

    public async Task<SurveySection> CreateSurveySectionAsync(HttpContext ctx, ActorInfo actor, string surveyId, CreateSurveySectionRequest request, CancellationToken cancellationToken = default)
    {
        var title = (request.Title ?? "").Trim();
        if (title.Length == 0 || title.Length > 200)
            throw AppException.BadRequest("VALIDATION_ERROR", "title required (max 200 chars)");
        if (request.Description.Length > 1000)
            throw AppException.BadRequest("VALIDATION_ERROR", "description too long (max 1000 chars)");

        var tenantId = ctx.GetTenantId();
        var section = new SurveySection
        {
            SurveyId = surveyId,
            Title = title,
            Description = request.Description.Trim(),
            SortOrder = request.SortOrder,
            IsRequired = request.IsRequired,
            TenantId = tenantId
        };

        try
        {
            var created = await _store.CreateSurveySectionAsync(section, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Create,
                Entity = "engagement_survey_sections",
                EntityId = created.Id,
                NewValue = new Dictionary<string, object?> { ["surveyId"] = created.SurveyId, ["title"] = created.Title }
            }, cancellationToken);
            return created;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create survey section");
            throw AppException.Internal("INTERNAL_ERROR", "failed to create survey section");
        }
    }

    public async Task<SurveySection> UpdateSurveySectionAsync(HttpContext ctx, ActorInfo actor, string id, UpdateSurveySectionRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        var existing = await _store.GetSurveySectionAsync(id, tenantId, cancellationToken);
        if (existing is null)
            throw AppException.NotFound("SECTION_NOT_FOUND", "survey section not found");

        if (request.Title is not null) { var t = request.Title.Trim(); if (t.Length == 0 || t.Length > 200) throw AppException.BadRequest("VALIDATION_ERROR", "title required"); existing.Title = t; }
        if (request.Description is not null) existing.Description = request.Description.Trim();
        if (request.SortOrder is not null) existing.SortOrder = request.SortOrder.Value;
        if (request.IsRequired is not null) existing.IsRequired = request.IsRequired.Value;

        try
        {
            var updated = await _store.UpdateSurveySectionAsync(existing, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Update,
                Entity = "engagement_survey_sections",
                EntityId = id,
                NewValue = new Dictionary<string, object?> { ["title"] = updated.Title, ["sortOrder"] = updated.SortOrder }
            }, cancellationToken);
            return updated;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update survey section {Id}", id);
            throw AppException.Internal("INTERNAL_ERROR", "failed to update survey section");
        }
    }

    public async Task DeleteSurveySectionAsync(HttpContext ctx, ActorInfo actor, string id, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        var existing = await _store.GetSurveySectionAsync(id, tenantId, cancellationToken);
        if (existing is null)
            throw AppException.NotFound("SECTION_NOT_FOUND", "survey section not found");

        try
        {
            await _store.DeleteSurveySectionAsync(id, tenantId, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Delete,
                Entity = "engagement_survey_sections",
                EntityId = id,
                OldValue = new Dictionary<string, object?> { ["title"] = existing.Title }
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete survey section {Id}", id);
            throw AppException.Internal("INTERNAL_ERROR", "failed to delete survey section");
        }
    }

    // ==================== SURVEY QUESTIONS ====================
    public Task<List<SurveyQuestion>> ListSurveyQuestionsAsync(string sectionId, string tenantId, CancellationToken cancellationToken = default) =>
        _store.ListSurveyQuestionsAsync(sectionId, tenantId, cancellationToken);

    public async Task<SurveyQuestion> CreateSurveyQuestionAsync(HttpContext ctx, ActorInfo actor, string sectionId, CreateSurveyQuestionRequest request, CancellationToken cancellationToken = default)
    {
        var title = (request.Title ?? "").Trim();
        if (title.Length == 0 || title.Length > 300)
            throw AppException.BadRequest("VALIDATION_ERROR", "title required (max 300 chars)");
        if (!EngagementValues.QuestionTypes.Contains(request.QuestionType))
            throw AppException.BadRequest("VALIDATION_ERROR", "invalid question type");
        if (request.Description.Length > 1000)
            throw AppException.BadRequest("VALIDATION_ERROR", "description too long");

        var tenantId = ctx.GetTenantId();
        var question = new SurveyQuestion
        {
            SectionId = sectionId,
            Title = title,
            Description = request.Description.Trim(),
            QuestionType = request.QuestionType,
            OptionsJson = request.OptionsJson,
            IsRequired = request.IsRequired,
            MinValue = request.MinValue,
            MaxValue = request.MaxValue,
            SortOrder = request.SortOrder,
            Weight = request.Weight,
            TenantId = tenantId
        };

        try
        {
            var created = await _store.CreateSurveyQuestionAsync(question, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Create,
                Entity = "engagement_survey_questions",
                EntityId = created.Id,
                NewValue = new Dictionary<string, object?> { ["sectionId"] = created.SectionId, ["title"] = created.Title, ["questionType"] = created.QuestionType }
            }, cancellationToken);
            return created;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create survey question");
            throw AppException.Internal("INTERNAL_ERROR", "failed to create survey question");
        }
    }

    public async Task<SurveyQuestion> UpdateSurveyQuestionAsync(HttpContext ctx, ActorInfo actor, string id, UpdateSurveyQuestionRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        var existing = await _store.GetSurveyQuestionAsync(id, tenantId, cancellationToken);
        if (existing is null)
            throw AppException.NotFound("QUESTION_NOT_FOUND", "survey question not found");

        if (request.Title is not null) { var t = request.Title.Trim(); if (t.Length == 0 || t.Length > 300) throw AppException.BadRequest("VALIDATION_ERROR", "title required"); existing.Title = t; }
        if (request.Description is not null) existing.Description = request.Description.Trim();
        if (request.QuestionType is not null) { if (!EngagementValues.QuestionTypes.Contains(request.QuestionType)) throw AppException.BadRequest("VALIDATION_ERROR", "invalid question type"); existing.QuestionType = request.QuestionType; }
        if (request.OptionsJson is not null) existing.OptionsJson = request.OptionsJson;
        if (request.IsRequired is not null) existing.IsRequired = request.IsRequired.Value;
        if (request.MinValue is not null) existing.MinValue = request.MinValue;
        if (request.MaxValue is not null) existing.MaxValue = request.MaxValue;
        if (request.SortOrder is not null) existing.SortOrder = request.SortOrder.Value;
        if (request.Weight is not null) existing.Weight = request.Weight.Value;

        try
        {
            var updated = await _store.UpdateSurveyQuestionAsync(existing, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Update,
                Entity = "engagement_survey_questions",
                EntityId = id,
                NewValue = new Dictionary<string, object?> { ["title"] = updated.Title, ["questionType"] = updated.QuestionType }
            }, cancellationToken);
            return updated;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update survey question {Id}", id);
            throw AppException.Internal("INTERNAL_ERROR", "failed to update survey question");
        }
    }

    public async Task DeleteSurveyQuestionAsync(HttpContext ctx, ActorInfo actor, string id, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        var existing = await _store.GetSurveyQuestionAsync(id, tenantId, cancellationToken);
        if (existing is null)
            throw AppException.NotFound("QUESTION_NOT_FOUND", "survey question not found");

        try
        {
            await _store.DeleteSurveyQuestionAsync(id, tenantId, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Delete,
                Entity = "engagement_survey_questions",
                EntityId = id,
                OldValue = new Dictionary<string, object?> { ["title"] = existing.Title }
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete survey question {Id}", id);
            throw AppException.Internal("INTERNAL_ERROR", "failed to delete survey question");
        }
    }

    // ==================== SURVEY RESPONSES ====================
    public Task<List<SurveyResponse>> ListSurveyResponsesAsync(string surveyId, string? respondentId = null, string? status = null, CancellationToken cancellationToken = default) =>
        _store.ListSurveyResponsesAsync(surveyId, respondentId, status, cancellationToken);

    public Task<SurveyResponse?> GetSurveyResponseAsync(string id, string tenantId, CancellationToken cancellationToken = default) =>
        _store.GetSurveyResponseAsync(id, tenantId, cancellationToken);

    public async Task<SurveyResponse> CreateSurveyResponseAsync(HttpContext ctx, ActorInfo actor, CreateSurveyResponseRequest request, CancellationToken cancellationToken = default)
    {
        var respondentName = (request.RespondentName ?? "").Trim();
        if (respondentName.Length == 0 || respondentName.Length > 200)
            throw AppException.BadRequest("VALIDATION_ERROR", "respondent name required (max 200 chars)");
        if (!EngagementValues.ResponseStatuses.Contains(request.Status))
            throw AppException.BadRequest("VALIDATION_ERROR", "invalid status");

        var tenantId = ctx.GetTenantId();
        var response = new SurveyResponse
        {
            RespondentName = respondentName,
            Status = request.Status,
            SubmittedAt = request.SubmittedAt,
            TenantId = tenantId
        };

        try
        {
            var created = await _store.CreateSurveyResponseAsync(response, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Create,
                Entity = "engagement_survey_responses",
                EntityId = created.Id,
                NewValue = new Dictionary<string, object?> { ["surveyId"] = created.SurveyId, ["respondentName"] = created.RespondentName, ["status"] = created.Status }
            }, cancellationToken);
            return created;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create survey response");
            throw AppException.Internal("INTERNAL_ERROR", "failed to create survey response");
        }
    }

    public async Task<SurveyResponse> UpdateSurveyResponseAsync(HttpContext ctx, ActorInfo actor, string id, UpdateSurveyResponseRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        var existing = await _store.GetSurveyResponseAsync(id, tenantId, cancellationToken);
        if (existing is null)
            throw AppException.NotFound("RESPONSE_NOT_FOUND", "survey response not found");

        if (request.RespondentName is not null) { var t = request.RespondentName.Trim(); if (t.Length == 0 || t.Length > 200) throw AppException.BadRequest("VALIDATION_ERROR", "respondent name required"); existing.RespondentName = t; }
        if (request.Status is not null) { if (!EngagementValues.ResponseStatuses.Contains(request.Status)) throw AppException.BadRequest("VALIDATION_ERROR", "invalid status"); existing.Status = request.Status; }
        if (request.SubmittedAt is not null) existing.SubmittedAt = request.SubmittedAt;

        try
        {
            var updated = await _store.UpdateSurveyResponseAsync(existing, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Update,
                Entity = "engagement_survey_responses",
                EntityId = id,
                NewValue = new Dictionary<string, object?> { ["status"] = updated.Status }
            }, cancellationToken);
            return updated;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update survey response {Id}", id);
            throw AppException.Internal("INTERNAL_ERROR", "failed to update survey response");
        }
    }

    // ==================== SURVEY ANSWERS ====================
    public Task<List<SurveyAnswer>> ListSurveyAnswersAsync(string responseId, string tenantId, CancellationToken cancellationToken = default) =>
        _store.ListSurveyAnswersAsync(responseId, tenantId, cancellationToken);

    public async Task<SurveyAnswer> CreateSurveyAnswerAsync(HttpContext ctx, ActorInfo actor, CreateSurveyAnswerRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.QuestionId))
            throw AppException.BadRequest("VALIDATION_ERROR", "questionId is required");

        var tenantId = ctx.GetTenantId();
        var answer = new SurveyAnswer
        {
            QuestionId = request.QuestionId.Trim(),
            AnswerText = request.AnswerText.Trim(),
            AnswerValue = request.AnswerValue,
            SelectedOptionIdsJson = request.SelectedOptionIdsJson,
            TenantId = tenantId
        };

        try
        {
            var created = await _store.CreateSurveyAnswerAsync(answer, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Create,
                Entity = "engagement_survey_answers",
                EntityId = created.Id,
                NewValue = new Dictionary<string, object?> { ["questionId"] = created.QuestionId, ["answerValue"] = created.AnswerValue }
            }, cancellationToken);
            return created;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create survey answer");
            throw AppException.Internal("INTERNAL_ERROR", "failed to create survey answer");
        }
    }

    // ==================== POLLS ====================
    public Task<List<Poll>> ListPollsAsync(string tenantId, bool includeInactive = false, CancellationToken cancellationToken = default) =>
        _store.ListPollsAsync(tenantId, includeInactive, cancellationToken);

    public Task<Poll?> GetPollAsync(string id, string tenantId, CancellationToken cancellationToken = default) =>
        _store.GetPollAsync(id, tenantId, cancellationToken);

    public async Task<Poll> CreatePollAsync(HttpContext ctx, ActorInfo actor, CreatePollRequest request, CancellationToken cancellationToken = default)
    {
        var code = (request.Code ?? "").Trim().ToLowerInvariant();
        var title = (request.Title ?? "").Trim();
        var description = (request.Description ?? "").Trim();
        var pollType = (request.PollType ?? "single").Trim();

        if (code.Length == 0 || code.Length > 60)
            throw AppException.BadRequest("VALIDATION_ERROR", "code required (max 60 chars)");
        if (!System.Text.RegularExpressions.Regex.IsMatch(code, @"^[a-z][a-z0-9_]*$"))
            throw AppException.BadRequest("VALIDATION_ERROR", "code must start with a letter; lowercase letters, digits, underscore");
        if (title.Length == 0 || title.Length > 200)
            throw AppException.BadRequest("VALIDATION_ERROR", "title required (max 200 chars)");
        if (!EngagementValues.PollTypes.Contains(pollType))
            throw AppException.BadRequest("VALIDATION_ERROR", "invalid poll type");

        var tenantId = ctx.GetTenantId();
        var existing = (await _store.ListPollsAsync(tenantId, true, cancellationToken))
            .FirstOrDefault(p => p.Code.Equals(code, StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
            throw AppException.Conflict("DUPLICATE_POLL", "a poll with this code already exists");

        var poll = new Poll
        {
            Code = code,
            Title = title,
            Description = description,
            PollType = pollType,
            Status = "draft",
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            AllowAnonymous = request.AllowAnonymous,
            AllowVoteChange = request.AllowVoteChange,
            MaxVotesPerUser = request.MaxVotesPerUser,
            TargetAudienceJson = request.TargetAudienceJson,
            TenantId = tenantId
        };

        try
        {
            var created = await _store.CreatePollAsync(poll, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Create,
                Entity = "engagement_polls",
                EntityId = created.Id,
                NewValue = new Dictionary<string, object?> { ["code"] = created.Code, ["title"] = created.Title, ["pollType"] = created.PollType }
            }, cancellationToken);
            return created;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create poll");
            throw AppException.Internal("INTERNAL_ERROR", "failed to create poll");
        }
    }

    public async Task<Poll> UpdatePollAsync(HttpContext ctx, ActorInfo actor, string id, UpdatePollRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        var existing = await _store.GetPollAsync(id, tenantId, cancellationToken);
        if (existing is null)
            throw AppException.NotFound("POLL_NOT_FOUND", "poll not found");

        if (request.Code is not null) { var c = request.Code.Trim().ToLowerInvariant(); if (!System.Text.RegularExpressions.Regex.IsMatch(c, @"^[a-z][a-z0-9_]*$")) throw AppException.BadRequest("VALIDATION_ERROR", "invalid code"); existing.Code = c; }
        if (request.Title is not null) { var t = request.Title.Trim(); if (t.Length == 0 || t.Length > 200) throw AppException.BadRequest("VALIDATION_ERROR", "title required"); existing.Title = t; }
        if (request.Description is not null) existing.Description = request.Description.Trim();
        if (request.PollType is not null) { if (!EngagementValues.PollTypes.Contains(request.PollType)) throw AppException.BadRequest("VALIDATION_ERROR", "invalid poll type"); existing.PollType = request.PollType; }
        if (request.Status is not null) { if (!EngagementValues.PollStatuses.Contains(request.Status)) throw AppException.BadRequest("VALIDATION_ERROR", "invalid status"); existing.Status = request.Status; }
        if (request.StartDate is not null) existing.StartDate = request.StartDate;
        if (request.EndDate is not null) existing.EndDate = request.EndDate;
        if (request.AllowAnonymous is not null) existing.AllowAnonymous = request.AllowAnonymous.Value;
        if (request.AllowVoteChange is not null) existing.AllowVoteChange = request.AllowVoteChange.Value;
        if (request.MaxVotesPerUser is not null) existing.MaxVotesPerUser = request.MaxVotesPerUser.Value;
        if (request.TargetAudienceJson is not null) existing.TargetAudienceJson = request.TargetAudienceJson;

        try
        {
            var updated = await _store.UpdatePollAsync(existing, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Update,
                Entity = "engagement_polls",
                EntityId = id,
                NewValue = new Dictionary<string, object?> { ["code"] = updated.Code, ["title"] = updated.Title, ["status"] = updated.Status }
            }, cancellationToken);
            return updated;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update poll {Id}", id);
            throw AppException.Internal("INTERNAL_ERROR", "failed to update poll");
        }
    }

    public async Task DeletePollAsync(HttpContext ctx, ActorInfo actor, string id, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        var existing = await _store.GetPollAsync(id, tenantId, cancellationToken);
        if (existing is null)
            throw AppException.NotFound("POLL_NOT_FOUND", "poll not found");

        try
        {
            await _store.SoftDeletePollAsync(id, tenantId, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Delete,
                Entity = "engagement_polls",
                EntityId = id,
                OldValue = new Dictionary<string, object?> { ["code"] = existing.Code, ["title"] = existing.Title },
                Metadata = new Dictionary<string, object?> { ["softDelete"] = true }
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete poll {Id}", id);
            throw AppException.Internal("INTERNAL_ERROR", "failed to delete poll");
        }
    }

    // ==================== POLL OPTIONS ====================
    public Task<List<PollOption>> ListPollOptionsAsync(string pollId, string tenantId, CancellationToken cancellationToken = default) =>
        _store.ListPollOptionsAsync(pollId, tenantId, cancellationToken);

    public async Task<PollOption> CreatePollOptionAsync(HttpContext ctx, ActorInfo actor, string pollId, CreatePollOptionRequest request, CancellationToken cancellationToken = default)
    {
        var title = (request.Title ?? "").Trim();
        if (title.Length == 0 || title.Length > 200)
            throw AppException.BadRequest("VALIDATION_ERROR", "title required (max 200 chars)");

        var tenantId = ctx.GetTenantId();
        var option = new PollOption
        {
            PollId = pollId,
            Title = title,
            Description = request.Description.Trim(),
            SortOrder = request.SortOrder,
            Color = request.Color.Trim(),
            TenantId = tenantId
        };

        try
        {
            var created = await _store.CreatePollOptionAsync(option, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Create,
                Entity = "engagement_poll_options",
                EntityId = created.Id,
                NewValue = new Dictionary<string, object?> { ["pollId"] = created.PollId, ["title"] = created.Title }
            }, cancellationToken);
            return created;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create poll option");
            throw AppException.Internal("INTERNAL_ERROR", "failed to create poll option");
        }
    }

    public async Task<PollOption> UpdatePollOptionAsync(HttpContext ctx, ActorInfo actor, string id, UpdatePollOptionRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        var existing = await _store.GetPollOptionAsync(id, tenantId, cancellationToken);
        if (existing is null)
            throw AppException.NotFound("OPTION_NOT_FOUND", "poll option not found");

        if (request.Title is not null) { var t = request.Title.Trim(); if (t.Length == 0 || t.Length > 200) throw AppException.BadRequest("VALIDATION_ERROR", "title required"); existing.Title = t; }
        if (request.Description is not null) existing.Description = request.Description.Trim();
        if (request.SortOrder is not null) existing.SortOrder = request.SortOrder.Value;
        if (request.Color is not null) existing.Color = request.Color.Trim();

        try
        {
            var updated = await _store.UpdatePollOptionAsync(existing, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Update,
                Entity = "engagement_poll_options",
                EntityId = id,
                NewValue = new Dictionary<string, object?> { ["title"] = updated.Title }
            }, cancellationToken);
            return updated;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update poll option {Id}", id);
            throw AppException.Internal("INTERNAL_ERROR", "failed to update poll option");
        }
    }

    public async Task DeletePollOptionAsync(HttpContext ctx, ActorInfo actor, string id, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        var existing = await _store.GetPollOptionAsync(id, tenantId, cancellationToken);
        if (existing is null)
            throw AppException.NotFound("OPTION_NOT_FOUND", "poll option not found");

        try
        {
            await _store.DeletePollOptionAsync(id, tenantId, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Delete,
                Entity = "engagement_poll_options",
                EntityId = id,
                OldValue = new Dictionary<string, object?> { ["title"] = existing.Title }
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete poll option {Id}", id);
            throw AppException.Internal("INTERNAL_ERROR", "failed to delete poll option");
        }
    }

    // ==================== POLL VOTES ====================
    public Task<List<PollVote>> ListPollVotesAsync(string pollId, string? voterId = null, CancellationToken cancellationToken = default) =>
        _store.ListPollVotesAsync(pollId, voterId, cancellationToken);

    public async Task<PollVote> CreatePollVoteAsync(HttpContext ctx, ActorInfo actor, CreatePollVoteRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        if (string.IsNullOrWhiteSpace(request.OptionId))
            throw AppException.BadRequest("VALIDATION_ERROR", "optionId is required");

        var pollId = ctx.Request.Query["pollId"].ToString();
        if (string.IsNullOrEmpty(pollId))
            throw AppException.BadRequest("VALIDATION_ERROR", "pollId query parameter is required");

        var existingVote = await _store.GetExistingVoteAsync(pollId, request.VoterId ?? actor.Id, cancellationToken);
        if (existingVote is not null)
            throw AppException.Conflict("DUPLICATE_VOTE", "a vote for this poll already exists");

        var vote = new PollVote
        {
            PollId = pollId,
            OptionId = request.OptionId.Trim(),
            VoterId = request.VoterId ?? actor.Id,
            VoterIp = request.VoterIp.Trim(),
            TenantId = tenantId
        };

        try
        {
            var created = await _store.CreatePollVoteAsync(vote, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Create,
                Entity = "engagement_poll_votes",
                EntityId = created.Id,
                NewValue = new Dictionary<string, object?> { ["pollId"] = created.PollId, ["optionId"] = created.OptionId, ["voterId"] = created.VoterId }
            }, cancellationToken);
            return created;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create poll vote");
            throw AppException.Internal("INTERNAL_ERROR", "failed to create poll vote");
        }
    }

    // ==================== REWARDS ====================
    public Task<List<RewardCatalog>> ListRewardsAsync(string tenantId, bool includeInactive = false, CancellationToken cancellationToken = default) =>
        _store.ListRewardsAsync(tenantId, includeInactive, cancellationToken);

    public Task<RewardCatalog?> GetRewardAsync(string id, string tenantId, CancellationToken cancellationToken = default) =>
        _store.GetRewardAsync(id, tenantId, cancellationToken);

    public async Task<RewardCatalog> CreateRewardAsync(HttpContext ctx, ActorInfo actor, CreateRewardRequest request, CancellationToken cancellationToken = default)
    {
        var code = (request.Code ?? "").Trim().ToLowerInvariant();
        var title = (request.Title ?? "").Trim();
        var category = (request.Category ?? "merchandise").Trim();

        if (code.Length == 0 || code.Length > 60)
            throw AppException.BadRequest("VALIDATION_ERROR", "code required (max 60 chars)");
        if (!System.Text.RegularExpressions.Regex.IsMatch(code, @"^[a-z][a-z0-9_]*$"))
            throw AppException.BadRequest("VALIDATION_ERROR", "code must start with a letter; lowercase letters, digits, underscore");
        if (title.Length == 0 || title.Length > 200)
            throw AppException.BadRequest("VALIDATION_ERROR", "title required (max 200 chars)");
        if (!EngagementValues.RewardCategories.Contains(category))
            throw AppException.BadRequest("VALIDATION_ERROR", "invalid reward category");

        var tenantId = ctx.GetTenantId();
        var existing = (await _store.ListRewardsAsync(tenantId, true, cancellationToken))
            .FirstOrDefault(r => r.Code.Equals(code, StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
            throw AppException.Conflict("DUPLICATE_REWARD", "a reward with this code already exists");

        var reward = new RewardCatalog
        {
            Code = code,
            Title = title,
            Description = request.Description.Trim(),
            Category = category,
            CostPoints = request.CostPoints,
            StockQuantity = request.StockQuantity,
            IsActive = request.IsActive,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            ImageUrl = request.ImageUrl,
            Terms = request.Terms,
            TenantId = tenantId
        };

        try
        {
            var created = await _store.CreateRewardAsync(reward, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Create,
                Entity = "engagement_rewards",
                EntityId = created.Id,
                NewValue = new Dictionary<string, object?> { ["code"] = created.Code, ["title"] = created.Title, ["costPoints"] = created.CostPoints }
            }, cancellationToken);
            return created;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create reward");
            throw AppException.Internal("INTERNAL_ERROR", "failed to create reward");
        }
    }

    public async Task<RewardCatalog> UpdateRewardAsync(HttpContext ctx, ActorInfo actor, string id, UpdateRewardRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        var existing = await _store.GetRewardAsync(id, tenantId, cancellationToken);
        if (existing is null)
            throw AppException.NotFound("REWARD_NOT_FOUND", "reward not found");

        if (request.Code is not null) { var c = request.Code.Trim().ToLowerInvariant(); if (!System.Text.RegularExpressions.Regex.IsMatch(c, @"^[a-z][a-z0-9_]*$")) throw AppException.BadRequest("VALIDATION_ERROR", "invalid code"); existing.Code = c; }
        if (request.Title is not null) { var t = request.Title.Trim(); if (t.Length == 0 || t.Length > 200) throw AppException.BadRequest("VALIDATION_ERROR", "title required"); existing.Title = t; }
        if (request.Description is not null) existing.Description = request.Description.Trim();
        if (request.Category is not null) { if (!EngagementValues.RewardCategories.Contains(request.Category)) throw AppException.BadRequest("VALIDATION_ERROR", "invalid category"); existing.Category = request.Category; }
        if (request.CostPoints is not null) existing.CostPoints = request.CostPoints.Value;
        if (request.StockQuantity is not null) existing.StockQuantity = request.StockQuantity.Value;
        if (request.IsActive is not null) existing.IsActive = request.IsActive.Value;
        if (request.StartDate is not null) existing.StartDate = request.StartDate;
        if (request.EndDate is not null) existing.EndDate = request.EndDate;
        if (request.ImageUrl is not null) existing.ImageUrl = request.ImageUrl;
        if (request.Terms is not null) existing.Terms = request.Terms;

        try
        {
            var updated = await _store.UpdateRewardAsync(existing, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Update,
                Entity = "engagement_rewards",
                EntityId = id,
                NewValue = new Dictionary<string, object?> { ["code"] = updated.Code, ["title"] = updated.Title, ["isActive"] = updated.IsActive }
            }, cancellationToken);
            return updated;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update reward {Id}", id);
            throw AppException.Internal("INTERNAL_ERROR", "failed to update reward");
        }
    }

    public async Task DeleteRewardAsync(HttpContext ctx, ActorInfo actor, string id, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        var existing = await _store.GetRewardAsync(id, tenantId, cancellationToken);
        if (existing is null)
            throw AppException.NotFound("REWARD_NOT_FOUND", "reward not found");

        try
        {
            await _store.SoftDeleteRewardAsync(id, tenantId, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Delete,
                Entity = "engagement_rewards",
                EntityId = id,
                OldValue = new Dictionary<string, object?> { ["code"] = existing.Code, ["title"] = existing.Title },
                Metadata = new Dictionary<string, object?> { ["softDelete"] = true }
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete reward {Id}", id);
            throw AppException.Internal("INTERNAL_ERROR", "failed to delete reward");
        }
    }

    // ==================== RECOGNITIONS ====================
    public Task<List<Recognition>> ListRecognitionsAsync(string tenantId, string? fromUserId = null, string? toUserId = null, CancellationToken cancellationToken = default) =>
        _store.ListRecognitionsAsync(tenantId, fromUserId, toUserId, cancellationToken);

    public Task<Recognition?> GetRecognitionAsync(string id, string tenantId, CancellationToken cancellationToken = default) =>
        _store.GetRecognitionAsync(id, tenantId, cancellationToken);

    public async Task<Recognition> CreateRecognitionAsync(HttpContext ctx, ActorInfo actor, CreateRecognitionRequest request, CancellationToken cancellationToken = default)
    {
        var code = (request.Code ?? "").Trim().ToLowerInvariant();
        var title = (request.Title ?? "").Trim();
        var recognitionType = (request.RecognitionType ?? "kudos").Trim();

        if (code.Length == 0 || code.Length > 60)
            throw AppException.BadRequest("VALIDATION_ERROR", "code required (max 60 chars)");
        if (!System.Text.RegularExpressions.Regex.IsMatch(code, @"^[a-z][a-z0-9_]*$"))
            throw AppException.BadRequest("VALIDATION_ERROR", "code must start with a letter; lowercase letters, digits, underscore");
        if (title.Length == 0 || title.Length > 200)
            throw AppException.BadRequest("VALIDATION_ERROR", "title required (max 200 chars)");
        if (!EngagementValues.RecognitionTypes.Contains(recognitionType))
            throw AppException.BadRequest("VALIDATION_ERROR", "invalid recognition type");
        if (string.IsNullOrWhiteSpace(request.ToUserId))
            throw AppException.BadRequest("VALIDATION_ERROR", "toUserId is required");

        var tenantId = ctx.GetTenantId();
        var recognition = new Recognition
        {
            Code = code,
            Title = title,
            Message = request.Message.Trim(),
            RecognitionType = recognitionType,
            FromUserId = actor.Id,
            FromUserName = actor.Username,
            ToUserId = request.ToUserId.Trim(),
            ToUserName = request.ToUserName.Trim(),
            PointsAwarded = request.PointsAwarded,
            BadgeId = request.BadgeId,
            Visibility = request.Visibility,
            Status = "published",
            TenantId = tenantId
        };

        try
        {
            var created = await _store.CreateRecognitionAsync(recognition, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Create,
                Entity = "engagement_recognitions",
                EntityId = created.Id,
                NewValue = new Dictionary<string, object?> { ["code"] = created.Code, ["title"] = created.Title, ["recognitionType"] = created.RecognitionType, ["pointsAwarded"] = created.PointsAwarded }
            }, cancellationToken);
            return created;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create recognition");
            throw AppException.Internal("INTERNAL_ERROR", "failed to create recognition");
        }
    }

    // ==================== POINTS ====================
    public Task<UserPoints?> GetUserPointsAsync(string userId, string tenantId, CancellationToken cancellationToken = default) =>
        _store.GetUserPointsAsync(userId, tenantId, cancellationToken);

    public async Task<UserPoints> AwardPointsAsync(HttpContext ctx, ActorInfo actor, string userId, int amount, string referenceType, string referenceId, string description, CancellationToken cancellationToken = default)
    {
        if (amount <= 0)
            throw AppException.BadRequest("VALIDATION_ERROR", "amount must be positive");

        var tenantId = ctx.GetTenantId();
        var existing = await _store.GetUserPointsAsync(userId, tenantId, cancellationToken);
        var nowText = TimeFmt.NowRfc3339();

        var points = existing ?? new UserPoints
        {
            UserId = userId,
            TenantId = tenantId,
            TotalPoints = 0,
            AvailablePoints = 0,
            LifetimeEarned = 0
        };

        points.TotalPoints += amount;
        points.AvailablePoints += amount;
        points.LifetimeEarned += amount;
        points.LastUpdated = nowText;

        var saved = await _store.UpsertUserPointsAsync(points, actor.Id, cancellationToken);

        var tx = new PointsTransaction
        {
            UserId = userId,
            Type = "earn",
            Amount = amount,
            ReferenceType = referenceType,
            ReferenceId = referenceId,
            Description = description,
            BalanceAfter = saved.AvailablePoints,
            TenantId = tenantId
        };
        await _store.CreatePointsTransactionAsync(tx, actor.Id, cancellationToken);

        try
        {
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Update,
                Entity = "engagement_user_points",
                EntityId = userId,
                NewValue = new Dictionary<string, object?> { ["totalPoints"] = saved.TotalPoints, ["availablePoints"] = saved.AvailablePoints, ["amountAwarded"] = amount }
            }, cancellationToken);
        }
        catch { /* audit failure must not fail points award */ }

        return saved;
    }

    public Task<List<PointsTransaction>> ListPointsTransactionsAsync(string userId, string tenantId, CancellationToken cancellationToken = default) =>
        _store.ListPointsTransactionsAsync(userId, tenantId, cancellationToken);

    // ==================== REDEMPTIONS ====================
    public Task<List<RewardRedemption>> ListRedemptionsAsync(string tenantId, string? userId = null, string? status = null, CancellationToken cancellationToken = default) =>
        _store.ListRedemptionsAsync(tenantId, userId, status, cancellationToken);

    public Task<RewardRedemption?> GetRedemptionAsync(string id, string tenantId, CancellationToken cancellationToken = default) =>
        _store.GetRedemptionAsync(id, tenantId, cancellationToken);

    public async Task<RewardRedemption> CreateRedemptionAsync(HttpContext ctx, ActorInfo actor, CreateRedemptionRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        var reward = await _store.GetRewardAsync(request.RewardId, tenantId, cancellationToken);
        if (reward is null)
            throw AppException.NotFound("REWARD_NOT_FOUND", "reward not found");
        if (!reward.IsActive)
            throw AppException.BadRequest("VALIDATION_ERROR", "reward is not active");
        if (reward.StockQuantity <= 0)
            throw AppException.BadRequest("VALIDATION_ERROR", "reward out of stock");

        var userPoints = await _store.GetUserPointsAsync(request.UserId, tenantId, cancellationToken);
        if (userPoints is null || userPoints.AvailablePoints < request.CostPoints)
            throw AppException.BadRequest("VALIDATION_ERROR", "insufficient points");

        var redemption = new RewardRedemption
        {
            UserId = request.UserId,
            RewardId = request.RewardId,
            RewardTitle = reward.Title,
            CostPoints = request.CostPoints,
            Status = "pending",
            TrackingNumber = request.TrackingNumber,
            Notes = request.Notes,
            TenantId = tenantId
        };

        try
        {
            var created = await _store.CreateRedemptionAsync(redemption, actor.Id, cancellationToken);

            userPoints.AvailablePoints -= request.CostPoints;
            await _store.UpsertUserPointsAsync(userPoints, actor.Id, cancellationToken);

            var tx = new PointsTransaction
            {
                UserId = request.UserId,
                Type = "redeem",
                Amount = -request.CostPoints,
                ReferenceType = "redemption",
                ReferenceId = created.Id,
                Description = $"Redeemed: {reward.Title}",
                BalanceAfter = userPoints.AvailablePoints,
                TenantId = tenantId
            };
            await _store.CreatePointsTransactionAsync(tx, actor.Id, cancellationToken);

            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Create,
                Entity = "engagement_reward_redemptions",
                EntityId = created.Id,
                NewValue = new Dictionary<string, object?> { ["userId"] = created.UserId, ["rewardId"] = created.RewardId, ["costPoints"] = created.CostPoints, ["status"] = created.Status }
            }, cancellationToken);
            return created;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create redemption");
            throw AppException.Internal("INTERNAL_ERROR", "failed to create redemption");
        }
    }

    public async Task<RewardRedemption> UpdateRedemptionAsync(HttpContext ctx, ActorInfo actor, string id, UpdateRedemptionRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        var existing = await _store.GetRedemptionAsync(id, tenantId, cancellationToken);
        if (existing is null)
            throw AppException.NotFound("REDEMPTION_NOT_FOUND", "redemption not found");

        if (request.Status is not null) { if (!EngagementValues.RedemptionStatuses.Contains(request.Status)) throw AppException.BadRequest("VALIDATION_ERROR", "invalid status"); existing.Status = request.Status; }
        if (request.ApprovedByName is not null) existing.ApprovedByName = request.ApprovedByName;
        if (request.ApprovedAt is not null) existing.ApprovedAt = request.ApprovedAt;
        if (request.FulfilledAt is not null) existing.FulfilledAt = request.FulfilledAt;
        if (request.TrackingNumber is not null) existing.TrackingNumber = request.TrackingNumber;
        if (request.Notes is not null) existing.Notes = request.Notes;

        try
        {
            var updated = await _store.UpdateRedemptionAsync(existing, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Update,
                Entity = "engagement_reward_redemptions",
                EntityId = id,
                NewValue = new Dictionary<string, object?> { ["status"] = updated.Status }
            }, cancellationToken);
            return updated;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update redemption {Id}", id);
            throw AppException.Internal("INTERNAL_ERROR", "failed to update redemption");
        }
    }

    // ==================== BADGES ====================
    public Task<List<Badge>> ListBadgesAsync(string tenantId, bool includeInactive = false, CancellationToken cancellationToken = default) =>
        _store.ListBadgesAsync(tenantId, includeInactive, cancellationToken);

    public async Task<Badge> CreateBadgeAsync(HttpContext ctx, ActorInfo actor, CreateBadgeRequest request, CancellationToken cancellationToken = default)
    {
        var code = (request.Code ?? "").Trim().ToLowerInvariant();
        var name = (request.Name ?? "").Trim();

        if (code.Length == 0 || code.Length > 60)
            throw AppException.BadRequest("VALIDATION_ERROR", "code required (max 60 chars)");
        if (!System.Text.RegularExpressions.Regex.IsMatch(code, @"^[a-z][a-z0-9_]*$"))
            throw AppException.BadRequest("VALIDATION_ERROR", "code must start with a letter; lowercase letters, digits, underscore");
        if (name.Length == 0 || name.Length > 200)
            throw AppException.BadRequest("VALIDATION_ERROR", "name required (max 200 chars)");

        var tenantId = ctx.GetTenantId();
        var existing = (await _store.ListBadgesAsync(tenantId, true, cancellationToken))
            .FirstOrDefault(b => b.Code.Equals(code, StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
            throw AppException.Conflict("DUPLICATE_BADGE", "a badge with this code already exists");

        var badge = new Badge
        {
            Code = code,
            Name = name,
            Description = request.Description.Trim(),
            ImageUrl = request.ImageUrl,
            Criteria = request.Criteria,
            PointsValue = request.PointsValue,
            IsActive = request.IsActive,
            TenantId = tenantId
        };

        try
        {
            var created = await _store.CreateBadgeAsync(badge, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Create,
                Entity = "engagement_badges",
                EntityId = created.Id,
                NewValue = new Dictionary<string, object?> { ["code"] = created.Code, ["name"] = created.Name, ["pointsValue"] = created.PointsValue }
            }, cancellationToken);
            return created;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create badge");
            throw AppException.Internal("INTERNAL_ERROR", "failed to create badge");
        }
    }

    public async Task<Badge> UpdateBadgeAsync(HttpContext ctx, ActorInfo actor, string id, UpdateBadgeRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        var existing = await _store.GetBadgeAsync(id, tenantId, cancellationToken);
        if (existing is null)
            throw AppException.NotFound("BADGE_NOT_FOUND", "badge not found");

        if (request.Code is not null) { var c = request.Code.Trim().ToLowerInvariant(); if (!System.Text.RegularExpressions.Regex.IsMatch(c, @"^[a-z][a-z0-9_]*$")) throw AppException.BadRequest("VALIDATION_ERROR", "invalid code"); existing.Code = c; }
        if (request.Name is not null) { var n = request.Name.Trim(); if (n.Length == 0 || n.Length > 200) throw AppException.BadRequest("VALIDATION_ERROR", "name required"); existing.Name = n; }
        if (request.Description is not null) existing.Description = request.Description.Trim();
        if (request.ImageUrl is not null) existing.ImageUrl = request.ImageUrl;
        if (request.Criteria is not null) existing.Criteria = request.Criteria;
        if (request.PointsValue is not null) existing.PointsValue = request.PointsValue.Value;
        if (request.IsActive is not null) existing.IsActive = request.IsActive.Value;

        try
        {
            var updated = await _store.UpdateBadgeAsync(existing, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Update,
                Entity = "engagement_badges",
                EntityId = id,
                NewValue = new Dictionary<string, object?> { ["code"] = updated.Code, ["name"] = updated.Name, ["isActive"] = updated.IsActive }
            }, cancellationToken);
            return updated;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update badge {Id}", id);
            throw AppException.Internal("INTERNAL_ERROR", "failed to update badge");
        }
    }

    // ==================== TICKETS ====================
    public Task<List<Ticket>> ListTicketsAsync(string tenantId, string? status = null, string? category = null, string? requesterId = null, string? assigneeId = null, CancellationToken cancellationToken = default) =>
        _store.ListTicketsAsync(tenantId, status, category, requesterId, assigneeId, cancellationToken);

    public Task<Ticket?> GetTicketAsync(string id, string tenantId, CancellationToken cancellationToken = default) =>
        _store.GetTicketAsync(id, tenantId, cancellationToken);

    public async Task<Ticket> CreateTicketAsync(HttpContext ctx, ActorInfo actor, CreateTicketRequest request, CancellationToken cancellationToken = default)
    {
        var ticketNumber = (request.TicketNumber ?? "").Trim();
        var title = (request.Title ?? "").Trim();
        var category = (request.Category ?? "other").Trim();
        var priority = (request.Priority ?? "medium").Trim();

        if (ticketNumber.Length == 0 || ticketNumber.Length > 50)
            throw AppException.BadRequest("VALIDATION_ERROR", "ticket number required (max 50 chars)");
        if (title.Length == 0 || title.Length > 300)
            throw AppException.BadRequest("VALIDATION_ERROR", "title required (max 300 chars)");
        if (!EngagementValues.TicketCategories.Contains(category))
            throw AppException.BadRequest("VALIDATION_ERROR", "invalid category");
        if (!EngagementValues.TicketPriorities.Contains(priority))
            throw AppException.BadRequest("VALIDATION_ERROR", "invalid priority");

        var tenantId = ctx.GetTenantId();
        var existing = (await _store.ListTicketsAsync(tenantId))
            .FirstOrDefault(t => t.TicketNumber.Equals(ticketNumber, StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
            throw AppException.Conflict("DUPLICATE_TICKET", "a ticket with this number already exists");

        var ticket = new Ticket
        {
            TicketNumber = ticketNumber,
            Title = title,
            Description = request.Description.Trim(),
            Category = category,
            Priority = priority,
            Status = "open",
            RequesterId = actor.Id,
            RequesterName = request.RequesterName.Trim(),
            RequesterEmail = request.RequesterEmail.Trim(),
            AssigneeId = request.AssigneeId,
            AssigneeName = request.AssigneeName.Trim(),
            Department = request.Department,
            Location = request.Location,
            SlaDueAt = request.SlaDueAt,
            TenantId = tenantId
        };

        try
        {
            var created = await _store.CreateTicketAsync(ticket, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Create,
                Entity = "engagement_tickets",
                EntityId = created.Id,
                NewValue = new Dictionary<string, object?> { ["ticketNumber"] = created.TicketNumber, ["title"] = created.Title, ["category"] = created.Category, ["priority"] = created.Priority, ["status"] = created.Status }
            }, cancellationToken);
            return created;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create ticket");
            throw AppException.Internal("INTERNAL_ERROR", "failed to create ticket");
        }
    }

    public async Task<Ticket> UpdateTicketAsync(HttpContext ctx, ActorInfo actor, string id, UpdateTicketRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        var existing = await _store.GetTicketAsync(id, tenantId, cancellationToken);
        if (existing is null)
            throw AppException.NotFound("TICKET_NOT_FOUND", "ticket not found");

        if (request.Title is not null) { var t = request.Title.Trim(); if (t.Length == 0 || t.Length > 300) throw AppException.BadRequest("VALIDATION_ERROR", "title required"); existing.Title = t; }
        if (request.Description is not null) existing.Description = request.Description.Trim();
        if (request.Category is not null) { if (!EngagementValues.TicketCategories.Contains(request.Category)) throw AppException.BadRequest("VALIDATION_ERROR", "invalid category"); existing.Category = request.Category; }
        if (request.Priority is not null) { if (!EngagementValues.TicketPriorities.Contains(request.Priority)) throw AppException.BadRequest("VALIDATION_ERROR", "invalid priority"); existing.Priority = request.Priority; }
        if (request.Status is not null) { if (!EngagementValues.TicketStatuses.Contains(request.Status)) throw AppException.BadRequest("VALIDATION_ERROR", "invalid status"); existing.Status = request.Status; }
        if (request.AssigneeId is not null) existing.AssigneeId = request.AssigneeId;
        if (request.AssigneeName is not null) existing.AssigneeName = request.AssigneeName;
        if (request.Department is not null) existing.Department = request.Department;
        if (request.Location is not null) existing.Location = request.Location;
        if (request.SlaDueAt is not null) existing.SlaDueAt = request.SlaDueAt;
        if (request.FirstResponseAt is not null) existing.FirstResponseAt = request.FirstResponseAt;
        if (request.ResolvedAt is not null) existing.ResolvedAt = request.ResolvedAt;
        if (request.ClosedAt is not null) existing.ClosedAt = request.ClosedAt;
        if (request.SatisfactionRating is not null) existing.SatisfactionRating = request.SatisfactionRating;
        if (request.SatisfactionComment is not null) existing.SatisfactionComment = request.SatisfactionComment;

        try
        {
            var updated = await _store.UpdateTicketAsync(existing, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Update,
                Entity = "engagement_tickets",
                EntityId = id,
                NewValue = new Dictionary<string, object?> { ["status"] = updated.Status, ["priority"] = updated.Priority, ["assigneeId"] = updated.AssigneeId }
            }, cancellationToken);
            return updated;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update ticket {Id}", id);
            throw AppException.Internal("INTERNAL_ERROR", "failed to update ticket");
        }
    }

    public async Task DeleteTicketAsync(HttpContext ctx, ActorInfo actor, string id, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        var existing = await _store.GetTicketAsync(id, tenantId, cancellationToken);
        if (existing is null)
            throw AppException.NotFound("TICKET_NOT_FOUND", "ticket not found");

        try
        {
            await _store.SoftDeleteTicketAsync(id, tenantId, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Delete,
                Entity = "engagement_tickets",
                EntityId = id,
                OldValue = new Dictionary<string, object?> { ["ticketNumber"] = existing.TicketNumber, ["title"] = existing.Title },
                Metadata = new Dictionary<string, object?> { ["softDelete"] = true }
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete ticket {Id}", id);
            throw AppException.Internal("INTERNAL_ERROR", "failed to delete ticket");
        }
    }

    // ==================== TICKET COMMENTS ====================
    public Task<List<TicketComment>> ListTicketCommentsAsync(string ticketId, string tenantId, CancellationToken cancellationToken = default) =>
        _store.ListTicketCommentsAsync(ticketId, tenantId, cancellationToken);

    public async Task<TicketComment> CreateTicketCommentAsync(HttpContext ctx, ActorInfo actor, string ticketId, CreateTicketCommentRequest request, CancellationToken cancellationToken = default)
    {
        var body = (request.Body ?? "").Trim();
        if (body.Length == 0 || body.Length > 5000)
            throw AppException.BadRequest("VALIDATION_ERROR", "body required (max 5000 chars)");
        if (!EngagementValues.CommentTypes.Contains(request.CommentType))
            throw AppException.BadRequest("VALIDATION_ERROR", "invalid comment type");

        var tenantId = ctx.GetTenantId();
        var comment = new TicketComment
        {
            TicketId = ticketId,
            AuthorId = actor.Id,
            AuthorName = actor.Username,
            AuthorRole = actor.Role,
            CommentType = request.CommentType,
            Body = body,
            IsEdited = false,
            TenantId = tenantId
        };

        try
        {
            var created = await _store.CreateTicketCommentAsync(comment, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Create,
                Entity = "engagement_ticket_comments",
                EntityId = created.Id,
                NewValue = new Dictionary<string, object?> { ["ticketId"] = created.TicketId, ["commentType"] = created.CommentType }
            }, cancellationToken);
            return created;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create ticket comment");
            throw AppException.Internal("INTERNAL_ERROR", "failed to create ticket comment");
        }
    }

    public async Task<TicketComment> UpdateTicketCommentAsync(HttpContext ctx, ActorInfo actor, string id, UpdateTicketCommentRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        var existing = await _store.ListTicketCommentsAsync("dummy", tenantId, cancellationToken);
        var comment = existing.FirstOrDefault(c => c.Id == id);
        if (comment is null)
            throw AppException.NotFound("COMMENT_NOT_FOUND", "ticket comment not found");

        if (request.Body is not null) { var b = request.Body.Trim(); if (b.Length == 0 || b.Length > 5000) throw AppException.BadRequest("VALIDATION_ERROR", "body required"); comment.Body = b; }
        if (request.IsEdited is not null) comment.IsEdited = request.IsEdited.Value;

        try
        {
            var updated = await _store.UpdateTicketCommentAsync(comment, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Update,
                Entity = "engagement_ticket_comments",
                EntityId = id,
                NewValue = new Dictionary<string, object?> { ["body"] = updated.Body }
            }, cancellationToken);
            return updated;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update ticket comment {Id}", id);
            throw AppException.Internal("INTERNAL_ERROR", "failed to update ticket comment");
        }
    }

    // ==================== TICKET ASSIGNMENTS ====================
    public Task<List<TicketAssignmentHistory>> ListTicketAssignmentsAsync(string ticketId, string tenantId, CancellationToken cancellationToken = default) =>
        _store.ListTicketAssignmentsAsync(ticketId, tenantId, cancellationToken);

    public async Task<TicketAssignmentHistory> CreateTicketAssignmentAsync(HttpContext ctx, ActorInfo actor, string ticketId, CreateTicketAssignmentRequest request, CancellationToken cancellationToken = default)
    {
        var assignedToId = (request.AssignedToId ?? "").Trim();
        if (assignedToId.Length == 0)
            throw AppException.BadRequest("VALIDATION_ERROR", "assignedToId is required");

        var tenantId = ctx.GetTenantId();
        var assignment = new TicketAssignmentHistory
        {
            TicketId = ticketId,
            AssignedToId = assignedToId,
            AssignedToName = request.AssignedToName.Trim(),
            AssignedById = actor.Id,
            AssignedByName = actor.Username,
            Reason = request.Reason,
            TenantId = tenantId
        };

        try
        {
            var created = await _store.CreateTicketAssignmentAsync(assignment, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Update,
                Entity = "engagement_ticket_assignments",
                EntityId = created.Id,
                NewValue = new Dictionary<string, object?> { ["ticketId"] = created.TicketId, ["assignedToId"] = created.AssignedToId, ["assignedById"] = created.AssignedById }
            }, cancellationToken);
            return created;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create ticket assignment");
            throw AppException.Internal("INTERNAL_ERROR", "failed to create ticket assignment");
        }
    }

    // ==================== TICKET ESCALATIONS ====================
    public Task<List<TicketEscalation>> ListTicketEscalationsAsync(string ticketId, string tenantId, CancellationToken cancellationToken = default) =>
        _store.ListTicketEscalationsAsync(ticketId, tenantId, cancellationToken);

    public async Task<TicketEscalation> CreateTicketEscalationAsync(HttpContext ctx, ActorInfo actor, string ticketId, CreateTicketEscalationRequest request, CancellationToken cancellationToken = default)
    {
        var escalatedToId = (request.EscalatedToId ?? "").Trim();
        if (escalatedToId.Length == 0)
            throw AppException.BadRequest("VALIDATION_ERROR", "escalatedToId is required");

        var tenantId = ctx.GetTenantId();
        var escalation = new TicketEscalation
        {
            TicketId = ticketId,
            EscalatedToId = escalatedToId,
            EscalatedToName = request.EscalatedToName.Trim(),
            EscalatedById = actor.Id,
            EscalatedByName = actor.Username,
            Reason = request.Reason,
            TenantId = tenantId
        };

        try
        {
            var created = await _store.CreateTicketEscalationAsync(escalation, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Update,
                Entity = "engagement_ticket_escalations",
                EntityId = created.Id,
                NewValue = new Dictionary<string, object?> { ["ticketId"] = created.TicketId, ["escalatedToId"] = created.EscalatedToId, ["reason"] = created.Reason }
            }, cancellationToken);
            return created;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create ticket escalation");
            throw AppException.Internal("INTERNAL_ERROR", "failed to create ticket escalation");
        }
    }

    // ==================== SLA POLICIES ====================
    public Task<List<SlaPolicy>> ListSlaPoliciesAsync(string tenantId, bool includeInactive = false, CancellationToken cancellationToken = default) =>
        _store.ListSlaPoliciesAsync(tenantId, includeInactive, cancellationToken);

    public async Task<SlaPolicy> CreateSlaPolicyAsync(HttpContext ctx, ActorInfo actor, CreateSlaPolicyRequest request, CancellationToken cancellationToken = default)
    {
        var name = (request.Name ?? "").Trim();
        var category = (request.Category ?? "other").Trim();
        var priority = (request.Priority ?? "medium").Trim();

        if (name.Length == 0 || name.Length > 200)
            throw AppException.BadRequest("VALIDATION_ERROR", "name required (max 200 chars)");
        if (!EngagementValues.TicketCategories.Contains(category))
            throw AppException.BadRequest("VALIDATION_ERROR", "invalid category");
        if (!EngagementValues.TicketPriorities.Contains(priority))
            throw AppException.BadRequest("VALIDATION_ERROR", "invalid priority");

        var tenantId = ctx.GetTenantId();
        var policy = new SlaPolicy
        {
            Name = name,
            Category = category,
            Priority = priority,
            ResponseTimeHours = request.ResponseTimeHours,
            ResolutionTimeHours = request.ResolutionTimeHours,
            IsActive = request.IsActive,
            TenantId = tenantId
        };

        try
        {
            var created = await _store.CreateSlaPolicyAsync(policy, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Create,
                Entity = "engagement_sla_policies",
                EntityId = created.Id,
                NewValue = new Dictionary<string, object?> { ["name"] = created.Name, ["category"] = created.Category, ["priority"] = created.Priority }
            }, cancellationToken);
            return created;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create SLA policy");
            throw AppException.Internal("INTERNAL_ERROR", "failed to create SLA policy");
        }
    }

    public async Task<SlaPolicy> UpdateSlaPolicyAsync(HttpContext ctx, ActorInfo actor, string id, UpdateSlaPolicyRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        var existing = await _store.GetSlaPolicyAsync(id, tenantId, cancellationToken);
        if (existing is null)
            throw AppException.NotFound("SLA_POLICY_NOT_FOUND", "SLA policy not found");

        if (request.Name is not null) { var n = request.Name.Trim(); if (n.Length == 0 || n.Length > 200) throw AppException.BadRequest("VALIDATION_ERROR", "name required"); existing.Name = n; }
        if (request.Category is not null) { if (!EngagementValues.TicketCategories.Contains(request.Category)) throw AppException.BadRequest("VALIDATION_ERROR", "invalid category"); existing.Category = request.Category; }
        if (request.Priority is not null) { if (!EngagementValues.TicketPriorities.Contains(request.Priority)) throw AppException.BadRequest("VALIDATION_ERROR", "invalid priority"); existing.Priority = request.Priority; }
        if (request.ResponseTimeHours is not null) existing.ResponseTimeHours = request.ResponseTimeHours.Value;
        if (request.ResolutionTimeHours is not null) existing.ResolutionTimeHours = request.ResolutionTimeHours.Value;
        if (request.IsActive is not null) existing.IsActive = request.IsActive.Value;

        try
        {
            var updated = await _store.UpdateSlaPolicyAsync(existing, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Update,
                Entity = "engagement_sla_policies",
                EntityId = id,
                NewValue = new Dictionary<string, object?> { ["name"] = updated.Name, ["responseTimeHours"] = updated.ResponseTimeHours, ["resolutionTimeHours"] = updated.ResolutionTimeHours }
            }, cancellationToken);
            return updated;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update SLA policy {Id}", id);
            throw AppException.Internal("INTERNAL_ERROR", "failed to update SLA policy");
        }
    }
}
