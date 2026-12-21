using System.Text.Json.Serialization;

namespace Savior.Modules.Engagement.Domain;

public static class EngagementValues
{
    public static readonly string[] SurveyStatuses = ["draft", "active", "closed", "archived"];
    public static readonly string[] SurveyTypes = ["engagement", "pulse", "exit", "training", "culture", "custom"];
    public static readonly string[] QuestionTypes = ["text", "textarea", "single_choice", "multiple_choice", "rating", "boolean", "date", "nps"];
    public static readonly string[] ResponseStatuses = ["started", "completed", "submitted"];
    public static readonly string[] PollStatuses = ["draft", "active", "closed", "archived"];
    public static readonly string[] PollTypes = ["single", "multiple"];
    public static readonly string[] RewardCategories = ["merchandise", "gift_card", "experience", "charity", "custom"];
    public static readonly string[] RecognitionTypes = ["kudos", "spot_award", "service_anniversary", "peer_nomination", "manager_appreciation"];
    public static readonly string[] PointsTransactionTypes = ["earn", "redeem", "expire", "adjust"];
    public static readonly string[] RedemptionStatuses = ["pending", "approved", "fulfilled", "rejected", "cancelled"];
    public static readonly string[] TicketStatuses = ["open", "in_progress", "pending_customer", "resolved", "closed", "rejected", "escalated"];
    public static readonly string[] TicketPriorities = ["low", "medium", "high", "urgent"];
    public static readonly string[] TicketCategories = ["payroll", "benefits", "it", "hr_policy", "workplace", "harassment", "facilities", "other"];
    public static readonly string[] CommentTypes = ["public", "internal"];
    public static readonly string[] SlaStatuses = ["active", "inactive"];
}

public sealed class SurveyTemplate
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("code")] public string Code { get; set; } = "";
    [JsonPropertyName("title")] public string Title { get; set; } = "";
    [JsonPropertyName("description")] public string Description { get; set; } = "";
    [JsonPropertyName("surveyType")] public string SurveyType { get; set; } = "";
    [JsonPropertyName("status")] public string Status { get; set; } = "draft";
    [JsonPropertyName("isAnonymous")] public bool IsAnonymous { get; set; } = false;
    [JsonPropertyName("allowMultipleResponses")] public bool AllowMultipleResponses { get; set; } = false;
    [JsonPropertyName("startDate")] public string? StartDate { get; set; }
    [JsonPropertyName("endDate")] public string? EndDate { get; set; }
    [JsonPropertyName("targetAudience")] public string TargetAudienceJson { get; set; } = "[]";
    [JsonPropertyName("tenantId")] public string TenantId { get; set; } = "";
    [JsonPropertyName("createdId")] public string CreatedId { get; set; } = "";
    [JsonPropertyName("updatedId")] public string UpdatedId { get; set; } = "";
    [JsonPropertyName("createdDate")] public string CreatedDate { get; set; } = "";
    [JsonPropertyName("updatedDate")] public string UpdatedDate { get; set; } = "";
    [JsonPropertyName("createdAt")] public string CreatedAt { get; set; } = "";
    [JsonPropertyName("updatedAt")] public string UpdatedAt { get; set; } = "";
    [JsonPropertyName("deletedAt")] public string? DeletedAt { get; set; }
}

public sealed class SurveySection
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("surveyId")] public string SurveyId { get; set; } = "";
    [JsonPropertyName("title")] public string Title { get; set; } = "";
    [JsonPropertyName("description")] public string Description { get; set; } = "";
    [JsonPropertyName("sortOrder")] public int SortOrder { get; set; } = 0;
    [JsonPropertyName("isRequired")] public bool IsRequired { get; set; } = false;
    [JsonPropertyName("tenantId")] public string TenantId { get; set; } = "";
    [JsonPropertyName("createdId")] public string CreatedId { get; set; } = "";
    [JsonPropertyName("createdDate")] public string CreatedDate { get; set; } = "";
}

public sealed class SurveyQuestion
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("sectionId")] public string SectionId { get; set; } = "";
    [JsonPropertyName("title")] public string Title { get; set; } = "";
    [JsonPropertyName("description")] public string Description { get; set; } = "";
    [JsonPropertyName("questionType")] public string QuestionType { get; set; } = "";
    [JsonPropertyName("options")] public string OptionsJson { get; set; } = "[]";
    [JsonPropertyName("isRequired")] public bool IsRequired { get; set; } = false;
    [JsonPropertyName("minValue")] public decimal? MinValue { get; set; }
    [JsonPropertyName("maxValue")] public decimal? MaxValue { get; set; }
    [JsonPropertyName("sortOrder")] public int SortOrder { get; set; } = 0;
    [JsonPropertyName("weight")] public decimal Weight { get; set; } = 1.0m;
    [JsonPropertyName("tenantId")] public string TenantId { get; set; } = "";
    [JsonPropertyName("createdId")] public string CreatedId { get; set; } = "";
    [JsonPropertyName("createdDate")] public string CreatedDate { get; set; } = "";
}

public sealed class SurveyResponse
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("surveyId")] public string SurveyId { get; set; } = "";
    [JsonPropertyName("respondentId")] public string? RespondentId { get; set; }
    [JsonPropertyName("respondentName")] public string RespondentName { get; set; } = "";
    [JsonPropertyName("status")] public string Status { get; set; } = "started";
    [JsonPropertyName("submittedAt")] public string? SubmittedAt { get; set; }
    [JsonPropertyName("tenantId")] public string TenantId { get; set; } = "";
    [JsonPropertyName("createdId")] public string CreatedId { get; set; } = "";
    [JsonPropertyName("createdDate")] public string CreatedDate { get; set; } = "";
    [JsonPropertyName("updatedAt")] public string UpdatedAt { get; set; } = "";
}

public sealed class SurveyAnswer
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("responseId")] public string ResponseId { get; set; } = "";
    [JsonPropertyName("questionId")] public string QuestionId { get; set; } = "";
    [JsonPropertyName("answerText")] public string AnswerText { get; set; } = "";
    [JsonPropertyName("answerValue")] public decimal? AnswerValue { get; set; }
    [JsonPropertyName("selectedOptionIds")] public string SelectedOptionIdsJson { get; set; } = "[]";
    [JsonPropertyName("tenantId")] public string TenantId { get; set; } = "";
    [JsonPropertyName("createdId")] public string CreatedId { get; set; } = "";
    [JsonPropertyName("createdDate")] public string CreatedDate { get; set; } = "";
}

public sealed class SurveySummary
{
    [JsonPropertyName("surveyId")] public string SurveyId { get; set; } = "";
    [JsonPropertyName("title")] public string Title { get; set; } = "";
    [JsonPropertyName("responseCount")] public int ResponseCount { get; set; }
    [JsonPropertyName("completionRate")] public decimal CompletionRate { get; set; }
    [JsonPropertyName("averageScore")] public decimal? AverageScore { get; set; }
}

public sealed class Poll
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("code")] public string Code { get; set; } = "";
    [JsonPropertyName("title")] public string Title { get; set; } = "";
    [JsonPropertyName("description")] public string Description { get; set; } = "";
    [JsonPropertyName("pollType")] public string PollType { get; set; } = "single";
    [JsonPropertyName("status")] public string Status { get; set; } = "draft";
    [JsonPropertyName("startDate")] public string? StartDate { get; set; }
    [JsonPropertyName("endDate")] public string? EndDate { get; set; }
    [JsonPropertyName("allowAnonymous")] public bool AllowAnonymous { get; set; } = false;
    [JsonPropertyName("allowVoteChange")] public bool AllowVoteChange { get; set; } = false;
    [JsonPropertyName("maxVotesPerUser")] public int MaxVotesPerUser { get; set; } = 1;
    [JsonPropertyName("targetAudience")] public string TargetAudienceJson { get; set; } = "[]";
    [JsonPropertyName("tenantId")] public string TenantId { get; set; } = "";
    [JsonPropertyName("createdId")] public string CreatedId { get; set; } = "";
    [JsonPropertyName("updatedId")] public string UpdatedId { get; set; } = "";
    [JsonPropertyName("createdDate")] public string CreatedDate { get; set; } = "";
    [JsonPropertyName("updatedDate")] public string UpdatedDate { get; set; } = "";
    [JsonPropertyName("createdAt")] public string CreatedAt { get; set; } = "";
    [JsonPropertyName("updatedAt")] public string UpdatedAt { get; set; } = "";
    [JsonPropertyName("deletedAt")] public string? DeletedAt { get; set; }
}

public sealed class PollOption
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("pollId")] public string PollId { get; set; } = "";
    [JsonPropertyName("title")] public string Title { get; set; } = "";
    [JsonPropertyName("description")] public string Description { get; set; } = "";
    [JsonPropertyName("sortOrder")] public int SortOrder { get; set; } = 0;
    [JsonPropertyName("color")] public string Color { get; set; } = "";
    [JsonPropertyName("tenantId")] public string TenantId { get; set; } = "";
    [JsonPropertyName("createdId")] public string CreatedId { get; set; } = "";
    [JsonPropertyName("createdDate")] public string CreatedDate { get; set; } = "";
}

public sealed class PollVote
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("pollId")] public string PollId { get; set; } = "";
    [JsonPropertyName("optionId")] public string OptionId { get; set; } = "";
    [JsonPropertyName("voterId")] public string? VoterId { get; set; }
    [JsonPropertyName("voterIp")] public string VoterIp { get; set; } = "";
    [JsonPropertyName("tenantId")] public string TenantId { get; set; } = "";
    [JsonPropertyName("createdAt")] public string CreatedAt { get; set; } = "";
}

public sealed class PollResult
{
    [JsonPropertyName("optionId")] public string OptionId { get; set; } = "";
    [JsonPropertyName("title")] public string Title { get; set; } = "";
    [JsonPropertyName("voteCount")] public int VoteCount { get; set; }
    [JsonPropertyName("percentage")] public decimal Percentage { get; set; }
}

public sealed class RewardCatalog
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("code")] public string Code { get; set; } = "";
    [JsonPropertyName("title")] public string Title { get; set; } = "";
    [JsonPropertyName("description")] public string Description { get; set; } = "";
    [JsonPropertyName("category")] public string Category { get; set; } = "";
    [JsonPropertyName("costPoints")] public int CostPoints { get; set; }
    [JsonPropertyName("stockQuantity")] public int StockQuantity { get; set; }
    [JsonPropertyName("isActive")] public bool IsActive { get; set; } = true;
    [JsonPropertyName("startDate")] public string? StartDate { get; set; }
    [JsonPropertyName("endDate")] public string? EndDate { get; set; }
    [JsonPropertyName("imageUrl")] public string ImageUrl { get; set; } = "";
    [JsonPropertyName("terms")] public string Terms { get; set; } = "";
    [JsonPropertyName("tenantId")] public string TenantId { get; set; } = "";
    [JsonPropertyName("createdId")] public string CreatedId { get; set; } = "";
    [JsonPropertyName("updatedId")] public string UpdatedId { get; set; } = "";
    [JsonPropertyName("createdDate")] public string CreatedDate { get; set; } = "";
    [JsonPropertyName("updatedDate")] public string UpdatedDate { get; set; } = "";
    [JsonPropertyName("createdAt")] public string CreatedAt { get; set; } = "";
    [JsonPropertyName("updatedAt")] public string UpdatedAt { get; set; } = "";
    [JsonPropertyName("deletedAt")] public string? DeletedAt { get; set; }
}

public sealed class Recognition
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("code")] public string Code { get; set; } = "";
    [JsonPropertyName("title")] public string Title { get; set; } = "";
    [JsonPropertyName("message")] public string Message { get; set; } = "";
    [JsonPropertyName("recognitionType")] public string RecognitionType { get; set; } = "kudos";
    [JsonPropertyName("fromUserId")] public string FromUserId { get; set; } = "";
    [JsonPropertyName("fromUserName")] public string FromUserName { get; set; } = "";
    [JsonPropertyName("toUserId")] public string ToUserId { get; set; } = "";
    [JsonPropertyName("toUserName")] public string ToUserName { get; set; } = "";
    [JsonPropertyName("pointsAwarded")] public int PointsAwarded { get; set; }
    [JsonPropertyName("badgeId")] public string? BadgeId { get; set; }
    [JsonPropertyName("visibility")] public string Visibility { get; set; } = "public";
    [JsonPropertyName("status")] public string Status { get; set; } = "published";
    [JsonPropertyName("tenantId")] public string TenantId { get; set; } = "";
    [JsonPropertyName("createdId")] public string CreatedId { get; set; } = "";
    [JsonPropertyName("createdDate")] public string CreatedDate { get; set; } = "";
}

public sealed class UserPoints
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("userId")] public string UserId { get; set; } = "";
    [JsonPropertyName("tenantId")] public string TenantId { get; set; } = "";
    [JsonPropertyName("totalPoints")] public int TotalPoints { get; set; }
    [JsonPropertyName("availablePoints")] public int AvailablePoints { get; set; }
    [JsonPropertyName("lifetimeEarned")] public int LifetimeEarned { get; set; }
    [JsonPropertyName("lastUpdated")] public string LastUpdated { get; set; } = "";
}

public sealed class PointsTransaction
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("userId")] public string UserId { get; set; } = "";
    [JsonPropertyName("type")] public string Type { get; set; } = "";
    [JsonPropertyName("amount")] public int Amount { get; set; }
    [JsonPropertyName("referenceType")] public string ReferenceType { get; set; } = "";
    [JsonPropertyName("referenceId")] public string ReferenceId { get; set; } = "";
    [JsonPropertyName("description")] public string Description { get; set; } = "";
    [JsonPropertyName("balanceAfter")] public int BalanceAfter { get; set; }
    [JsonPropertyName("tenantId")] public string TenantId { get; set; } = "";
    [JsonPropertyName("createdId")] public string CreatedId { get; set; } = "";
    [JsonPropertyName("createdAt")] public string CreatedAt { get; set; } = "";
}

public sealed class RewardRedemption
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("userId")] public string UserId { get; set; } = "";
    [JsonPropertyName("rewardId")] public string RewardId { get; set; } = "";
    [JsonPropertyName("rewardTitle")] public string RewardTitle { get; set; } = "";
    [JsonPropertyName("costPoints")] public int CostPoints { get; set; }
    [JsonPropertyName("status")] public string Status { get; set; } = "pending";
    [JsonPropertyName("approvedBy")] public string? ApprovedBy { get; set; }
    [JsonPropertyName("approvedByName")] public string? ApprovedByName { get; set; }
    [JsonPropertyName("approvedAt")] public string? ApprovedAt { get; set; }
    [JsonPropertyName("fulfilledAt")] public string? FulfilledAt { get; set; }
    [JsonPropertyName("trackingNumber")] public string TrackingNumber { get; set; } = "";
    [JsonPropertyName("notes")] public string Notes { get; set; } = "";
    [JsonPropertyName("tenantId")] public string TenantId { get; set; } = "";
    [JsonPropertyName("createdId")] public string CreatedId { get; set; } = "";
    [JsonPropertyName("createdDate")] public string CreatedDate { get; set; } = "";
    [JsonPropertyName("updatedAt")] public string UpdatedAt { get; set; } = "";
}

public sealed class Badge
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("code")] public string Code { get; set; } = "";
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("description")] public string Description { get; set; } = "";
    [JsonPropertyName("imageUrl")] public string ImageUrl { get; set; } = "";
    [JsonPropertyName("criteria")] public string Criteria { get; set; } = "";
    [JsonPropertyName("pointsValue")] public int PointsValue { get; set; }
    [JsonPropertyName("isActive")] public bool IsActive { get; set; } = true;
    [JsonPropertyName("tenantId")] public string TenantId { get; set; } = "";
    [JsonPropertyName("createdId")] public string CreatedId { get; set; } = "";
    [JsonPropertyName("createdDate")] public string CreatedDate { get; set; } = "";
}

public sealed class Ticket
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("ticketNumber")] public string TicketNumber { get; set; } = "";
    [JsonPropertyName("title")] public string Title { get; set; } = "";
    [JsonPropertyName("description")] public string Description { get; set; } = "";
    [JsonPropertyName("category")] public string Category { get; set; } = "";
    [JsonPropertyName("priority")] public string Priority { get; set; } = "medium";
    [JsonPropertyName("status")] public string Status { get; set; } = "open";
    [JsonPropertyName("requesterId")] public string RequesterId { get; set; } = "";
    [JsonPropertyName("requesterName")] public string RequesterName { get; set; } = "";
    [JsonPropertyName("requesterEmail")] public string RequesterEmail { get; set; } = "";
    [JsonPropertyName("assigneeId")] public string? AssigneeId { get; set; }
    [JsonPropertyName("assigneeName")] public string AssigneeName { get; set; } = "";
    [JsonPropertyName("department")] public string Department { get; set; } = "";
    [JsonPropertyName("location")] public string Location { get; set; } = "";
    [JsonPropertyName("slaDueAt")] public string? SlaDueAt { get; set; }
    [JsonPropertyName("firstResponseAt")] public string? FirstResponseAt { get; set; }
    [JsonPropertyName("resolvedAt")] public string? ResolvedAt { get; set; }
    [JsonPropertyName("closedAt")] public string? ClosedAt { get; set; }
    [JsonPropertyName("satisfactionRating")] public int? SatisfactionRating { get; set; }
    [JsonPropertyName("satisfactionComment")] public string SatisfactionComment { get; set; } = "";
    [JsonPropertyName("tenantId")] public string TenantId { get; set; } = "";
    [JsonPropertyName("createdId")] public string CreatedId { get; set; } = "";
    [JsonPropertyName("updatedId")] public string UpdatedId { get; set; } = "";
    [JsonPropertyName("createdDate")] public string CreatedDate { get; set; } = "";
    [JsonPropertyName("updatedDate")] public string UpdatedDate { get; set; } = "";
    [JsonPropertyName("createdAt")] public string CreatedAt { get; set; } = "";
    [JsonPropertyName("updatedAt")] public string UpdatedAt { get; set; } = "";
    [JsonPropertyName("deletedAt")] public string? DeletedAt { get; set; }
}

public sealed class TicketComment
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("ticketId")] public string TicketId { get; set; } = "";
    [JsonPropertyName("authorId")] public string AuthorId { get; set; } = "";
    [JsonPropertyName("authorName")] public string AuthorName { get; set; } = "";
    [JsonPropertyName("authorRole")] public string AuthorRole { get; set; } = "";
    [JsonPropertyName("commentType")] public string CommentType { get; set; } = "public";
    [JsonPropertyName("body")] public string Body { get; set; } = "";
    [JsonPropertyName("isEdited")] public bool IsEdited { get; set; } = false;
    [JsonPropertyName("tenantId")] public string TenantId { get; set; } = "";
    [JsonPropertyName("createdId")] public string CreatedId { get; set; } = "";
    [JsonPropertyName("createdDate")] public string CreatedDate { get; set; } = "";
    [JsonPropertyName("updatedAt")] public string UpdatedAt { get; set; } = "";
}

public sealed class TicketAssignmentHistory
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("ticketId")] public string TicketId { get; set; } = "";
    [JsonPropertyName("assignedToId")] public string AssignedToId { get; set; } = "";
    [JsonPropertyName("assignedToName")] public string AssignedToName { get; set; } = "";
    [JsonPropertyName("assignedById")] public string AssignedById { get; set; } = "";
    [JsonPropertyName("assignedByName")] public string AssignedByName { get; set; } = "";
    [JsonPropertyName("reason")] public string Reason { get; set; } = "";
    [JsonPropertyName("assignedAt")] public string AssignedAt { get; set; } = "";
    [JsonPropertyName("tenantId")] public string TenantId { get; set; } = "";
}

public sealed class SlaPolicy
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("category")] public string Category { get; set; } = "";
    [JsonPropertyName("priority")] public string Priority { get; set; } = "";
    [JsonPropertyName("responseTimeHours")] public int ResponseTimeHours { get; set; }
    [JsonPropertyName("resolutionTimeHours")] public int ResolutionTimeHours { get; set; }
    [JsonPropertyName("isActive")] public bool IsActive { get; set; } = true;
    [JsonPropertyName("tenantId")] public string TenantId { get; set; } = "";
    [JsonPropertyName("createdId")] public string CreatedId { get; set; } = "";
    [JsonPropertyName("createdDate")] public string CreatedDate { get; set; } = "";
}

public sealed class TicketEscalation
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("ticketId")] public string TicketId { get; set; } = "";
    [JsonPropertyName("escalatedToId")] public string EscalatedToId { get; set; } = "";
    [JsonPropertyName("escalatedToName")] public string EscalatedToName { get; set; } = "";
    [JsonPropertyName("escalatedById")] public string EscalatedById { get; set; } = "";
    [JsonPropertyName("escalatedByName")] public string EscalatedByName { get; set; } = "";
    [JsonPropertyName("reason")] public string Reason { get; set; } = "";
    [JsonPropertyName("escalatedAt")] public string EscalatedAt { get; set; } = "";
    [JsonPropertyName("tenantId")] public string TenantId { get; set; } = "";
}

public sealed class TicketSummary
{
    [JsonPropertyName("ticketId")] public string TicketId { get; set; } = "";
    [JsonPropertyName("ticketNumber")] public string TicketNumber { get; set; } = "";
    [JsonPropertyName("title")] public string Title { get; set; } = "";
    [JsonPropertyName("status")] public string Status { get; set; } = "";
    [JsonPropertyName("priority")] public string Priority { get; set; } = "";
    [JsonPropertyName("category")] public string Category { get; set; } = "";
    [JsonPropertyName("requesterName")] public string RequesterName { get; set; } = "";
    [JsonPropertyName("assigneeName")] public string AssigneeName { get; set; } = "";
    [JsonPropertyName("commentCount")] public int CommentCount { get; set; }
    [JsonPropertyName("slaDueAt")] public string? SlaDueAt { get; set; }
    [JsonPropertyName("isSlaBreached")] public bool IsSlaBreached { get; set; }
}

public sealed class EngagementPagedResponse<T>
{
    [JsonPropertyName("items")] public List<T> Items { get; set; } = [];
    [JsonPropertyName("totalCount")] public int TotalCount { get; set; }
    [JsonPropertyName("page")] public int Page { get; set; }
    [JsonPropertyName("pageSize")] public int PageSize { get; set; }
    [JsonPropertyName("totalPages")] public int TotalPages { get; set; }
}
