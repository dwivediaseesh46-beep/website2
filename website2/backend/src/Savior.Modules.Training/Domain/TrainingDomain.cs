using System.Text.Json.Serialization;

namespace Savior.Modules.Training.Domain;

public sealed class TrainingProgram
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("code")]
    public string Code { get; set; } = "";

    [JsonPropertyName("title")]
    public string Title { get; set; } = "";

    [JsonPropertyName("category")]
    public string Category { get; set; } = "";

    [JsonPropertyName("description")]
    public string Description { get; set; } = "";

    [JsonPropertyName("agenda")]
    public string? Agenda { get; set; }

    [JsonPropertyName("prerequisites")]
    public string? Prerequisites { get; set; }

    [JsonPropertyName("trainer")]
    public string Trainer { get; set; } = "";

    [JsonPropertyName("mode")]
    public string Mode { get; set; } = "Online";

    [JsonPropertyName("durationHours")]
    public decimal DurationHours { get; set; } = 2;

    [JsonPropertyName("scheduledDate")]
    public string ScheduledDate { get; set; } = "";

    [JsonPropertyName("scheduledTime")]
    public string ScheduledTime { get; set; } = "";

    [JsonPropertyName("venue")]
    public string Venue { get; set; } = "";

    [JsonPropertyName("seats")]
    public int Seats { get; set; } = 30;

    [JsonPropertyName("enrolledCount")]
    public int EnrolledCount { get; set; }

    [JsonPropertyName("isActive")]
    public bool IsActive { get; set; } = true;

    [JsonPropertyName("isPublished")]
    public bool IsPublished { get; set; } = true;

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("updatedId")]
    public string UpdatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";

    [JsonPropertyName("updatedDate")]
    public string UpdatedDate { get; set; } = "";

    [JsonPropertyName("createdAt")]
    public string CreatedAt { get; set; } = "";

    [JsonPropertyName("updatedAt")]
    public string UpdatedAt { get; set; } = "";

    [JsonPropertyName("deletedAt")]
    public string? DeletedAt { get; set; }
}

public sealed class TrainingEnrollment
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("trainingId")]
    public string TrainingId { get; set; } = "";

    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("candidateName")]
    public string CandidateName { get; set; } = "";

    [JsonPropertyName("userId")]
    public string UserId { get; set; } = "";

    [JsonPropertyName("status")]
    public string Status { get; set; } = "enrolled";

    [JsonPropertyName("enrolledAt")]
    public string? EnrolledAt { get; set; }

    [JsonPropertyName("startedAt")]
    public string? StartedAt { get; set; }

    [JsonPropertyName("completedAt")]
    public string? CompletedAt { get; set; }

    [JsonPropertyName("scheduledDate")]
    public string? ScheduledDate { get; set; }

    [JsonPropertyName("mode")]
    public string? Mode { get; set; }

    [JsonPropertyName("feedbackRating")]
    public int? FeedbackRating { get; set; }

    [JsonPropertyName("feedbackComments")]
    public string? FeedbackComments { get; set; }

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";
}

public sealed class TrainingSession
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("trainingId")]
    public string TrainingId { get; set; } = "";

    [JsonPropertyName("title")]
    public string Title { get; set; } = "";

    [JsonPropertyName("description")]
    public string Description { get; set; } = "";

    [JsonPropertyName("trainer")]
    public string Trainer { get; set; } = "";

    [JsonPropertyName("scheduledDate")]
    public string ScheduledDate { get; set; } = "";

    [JsonPropertyName("scheduledTime")]
    public string ScheduledTime { get; set; } = "";

    [JsonPropertyName("venue")]
    public string Venue { get; set; } = "";

    [JsonPropertyName("durationHours")]
    public decimal DurationHours { get; set; } = 1;

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";
}

public sealed class TrainingFeedback
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("enrollmentId")]
    public string EnrollmentId { get; set; } = "";

    [JsonPropertyName("rating")]
    public int Rating { get; set; }

    [JsonPropertyName("comments")]
    public string Comments { get; set; } = "";

    [JsonPropertyName("submittedAt")]
    public string? SubmittedAt { get; set; }

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";
}

public sealed class TrainingCertificate
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("enrollmentId")]
    public string EnrollmentId { get; set; } = "";

    [JsonPropertyName("certificateNo")]
    public string CertificateNo { get; set; } = "";

    [JsonPropertyName("issuedAt")]
    public string? IssuedAt { get; set; }

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";
}

public sealed class TrainingPagedResponse<T>
{
    [JsonPropertyName("items")]
    public List<T> Items { get; set; } = [];

    [JsonPropertyName("totalCount")]
    public int TotalCount { get; set; }

    [JsonPropertyName("page")]
    public int Page { get; set; }

    [JsonPropertyName("pageSize")]
    public int PageSize { get; set; }

    [JsonPropertyName("totalPages")]
    public int TotalPages { get; set; }
}

public static class TrainingValues
{
    public static readonly string[] Statuses = ["enrolled", "in_progress", "completed", "dropped"];
    public static readonly string[] Modes = ["Online", "Classroom", "Hybrid"];
    public static readonly string[] Categories = ["Technical", "Compliance", "Safety", "Leadership", "Soft Skills", "Product"];
}

// ============ ENTERPRISE LMS MODELS ============

// Content Management
public sealed class TrainingContent
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("programId")]
    public string ProgramId { get; set; } = "";

    [JsonPropertyName("parentContentId")]
    public string? ParentContentId { get; set; }

    [JsonPropertyName("title")]
    public string Title { get; set; } = "";

    [JsonPropertyName("description")]
    public string Description { get; set; } = "";

    [JsonPropertyName("contentType")]
    public string ContentType { get; set; } = "";

    [JsonPropertyName("version")]
    public string Version { get; set; } = "1.0";

    [JsonPropertyName("locale")]
    public string Locale { get; set; } = "en-US";

    [JsonPropertyName("sourceUrl")]
    public string? SourceUrl { get; set; }

    [JsonPropertyName("storagePath")]
    public string? StoragePath { get; set; }

    [JsonPropertyName("manifestData")]
    public object? ManifestData { get; set; }

    [JsonPropertyName("launchUrl")]
    public string? LaunchUrl { get; set; }

    [JsonPropertyName("completionThreshold")]
    public int CompletionThreshold { get; set; } = 80;

    [JsonPropertyName("maxAttempts")]
    public int MaxAttempts { get; set; } = 3;

    [JsonPropertyName("durationMinutes")]
    public int? DurationMinutes { get; set; }

    [JsonPropertyName("isActive")]
    public bool IsActive { get; set; } = true;

    [JsonPropertyName("isRequired")]
    public bool IsRequired { get; set; } = true;

    [JsonPropertyName("sortOrder")]
    public int SortOrder { get; set; } = 0;

    [JsonPropertyName("prerequisites")]
    public object? Prerequisites { get; set; }

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";

    [JsonPropertyName("updatedId")]
    public string UpdatedId { get; set; } = "";

    [JsonPropertyName("updatedDate")]
    public string UpdatedDate { get; set; } = "";

    [JsonPropertyName("createdAt")]
    public string CreatedAt { get; set; } = "";

    [JsonPropertyName("updatedAt")]
    public string UpdatedAt { get; set; } = "";

    [JsonPropertyName("deletedAt")]
    public string? DeletedAt { get; set; }
}

// Learning Paths
public sealed class TrainingLearningPath
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("code")]
    public string Code { get; set; } = "";

    [JsonPropertyName("title")]
    public string Title { get; set; } = "";

    [JsonPropertyName("description")]
    public string Description { get; set; } = "";

    [JsonPropertyName("category")]
    public string Category { get; set; } = "";

    [JsonPropertyName("isActive")]
    public bool IsActive { get; set; } = true;

    [JsonPropertyName("isPublished")]
    public bool IsPublished { get; set; } = true;

    [JsonPropertyName("dripSchedule")]
    public object? DripSchedule { get; set; }

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";

    [JsonPropertyName("updatedId")]
    public string UpdatedId { get; set; } = "";

    [JsonPropertyName("updatedDate")]
    public string UpdatedDate { get; set; } = "";

    [JsonPropertyName("createdAt")]
    public string CreatedAt { get; set; } = "";

    [JsonPropertyName("updatedAt")]
    public string UpdatedAt { get; set; } = "";

    [JsonPropertyName("deletedAt")]
    public string? DeletedAt { get; set; }
}

public sealed class TrainingLearningPathItem
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("learningPathId")]
    public string LearningPathId { get; set; } = "";

    [JsonPropertyName("contentId")]
    public string? ContentId { get; set; }

    [JsonPropertyName("programId")]
    public string? ProgramId { get; set; }

    [JsonPropertyName("title")]
    public string Title { get; set; } = "";

    [JsonPropertyName("description")]
    public string Description { get; set; } = "";

    [JsonPropertyName("itemType")]
    public string ItemType { get; set; } = "";

    [JsonPropertyName("isRequired")]
    public bool IsRequired { get; set; } = true;

    [JsonPropertyName("sortOrder")]
    public int SortOrder { get; set; } = 0;

    [JsonPropertyName("unlockAfterDays")]
    public int? UnlockAfterDays { get; set; }

    [JsonPropertyName("unlockAfterItemId")]
    public string? UnlockAfterItemId { get; set; }

    [JsonPropertyName("prerequisites")]
    public object? Prerequisites { get; set; }

    [JsonPropertyName("dripDate")]
    public string? DripDate { get; set; }

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";

    [JsonPropertyName("updatedId")]
    public string UpdatedId { get; set; } = "";

    [JsonPropertyName("updatedDate")]
    public string UpdatedDate { get; set; } = "";

    [JsonPropertyName("createdAt")]
    public string CreatedAt { get; set; } = "";

    [JsonPropertyName("updatedAt")]
    public string UpdatedAt { get; set; } = "";

    [JsonPropertyName("deletedAt")]
    public string? DeletedAt { get; set; }
}

public sealed class TrainingUserLearningPath
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("userId")]
    public string UserId { get; set; } = "";

    [JsonPropertyName("learningPathId")]
    public string LearningPathId { get; set; } = "";

    [JsonPropertyName("status")]
    public string Status { get; set; } = "not_started";

    [JsonPropertyName("enrolledAt")]
    public string? EnrolledAt { get; set; }

    [JsonPropertyName("startedAt")]
    public string? StartedAt { get; set; }

    [JsonPropertyName("completedAt")]
    public string? CompletedAt { get; set; }

    [JsonPropertyName("expiresAt")]
    public string? ExpiresAt { get; set; }

    [JsonPropertyName("currentItemId")]
    public string? CurrentItemId { get; set; }

    [JsonPropertyName("progressPercent")]
    public decimal ProgressPercent { get; set; } = 0;

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";

    [JsonPropertyName("updatedId")]
    public string UpdatedId { get; set; } = "";

    [JsonPropertyName("updatedDate")]
    public string UpdatedDate { get; set; } = "";

    [JsonPropertyName("createdAt")]
    public string CreatedAt { get; set; } = "";

    [JsonPropertyName("updatedAt")]
    public string UpdatedAt { get; set; } = "";

    [JsonPropertyName("deletedAt")]
    public string? DeletedAt { get; set; }
}

public sealed class TrainingUserLearningPathItem
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("userLearningPathId")]
    public string UserLearningPathId { get; set; } = "";

    [JsonPropertyName("learningPathItemId")]
    public string LearningPathItemId { get; set; } = "";

    [JsonPropertyName("status")]
    public string Status { get; set; } = "locked";

    [JsonPropertyName("startedAt")]
    public string? StartedAt { get; set; }

    [JsonPropertyName("completedAt")]
    public string? CompletedAt { get; set; }

    [JsonPropertyName("score")]
    public decimal? Score { get; set; }

    [JsonPropertyName("attemptCount")]
    public int AttemptCount { get; set; } = 0;

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";

    [JsonPropertyName("updatedId")]
    public string UpdatedId { get; set; } = "";

    [JsonPropertyName("updatedDate")]
    public string UpdatedDate { get; set; } = "";

    [JsonPropertyName("createdAt")]
    public string CreatedAt { get; set; } = "";

    [JsonPropertyName("updatedAt")]
    public string UpdatedAt { get; set; } = "";

    [JsonPropertyName("deletedAt")]
    public string? DeletedAt { get; set; }
}

// Question Banks & Assessments
public sealed class TrainingQuestionBank
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("code")]
    public string Code { get; set; } = "";

    [JsonPropertyName("title")]
    public string Title { get; set; } = "";

    [JsonPropertyName("description")]
    public string Description { get; set; } = "";

    [JsonPropertyName("category")]
    public string Category { get; set; } = "";

    [JsonPropertyName("tags")]
    public string[] Tags { get; set; } = [];

    [JsonPropertyName("isActive")]
    public bool IsActive { get; set; } = true;

    [JsonPropertyName("isShared")]
    public bool IsShared { get; set; } = false;

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";

    [JsonPropertyName("updatedId")]
    public string UpdatedId { get; set; } = "";

    [JsonPropertyName("updatedDate")]
    public string UpdatedDate { get; set; } = "";

    [JsonPropertyName("createdAt")]
    public string CreatedAt { get; set; } = "";

    [JsonPropertyName("updatedAt")]
    public string UpdatedAt { get; set; } = "";

    [JsonPropertyName("deletedAt")]
    public string? DeletedAt { get; set; }
}

public sealed class TrainingQuestion
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("bankId")]
    public string BankId { get; set; } = "";

    [JsonPropertyName("questionText")]
    public string QuestionText { get; set; } = "";

    [JsonPropertyName("questionType")]
    public string QuestionType { get; set; } = "";

    [JsonPropertyName("difficulty")]
    public string Difficulty { get; set; } = "medium";

    [JsonPropertyName("points")]
    public int Points { get; set; } = 1;

    [JsonPropertyName("options")]
    public object? Options { get; set; }

    [JsonPropertyName("correctAnswer")]
    public object? CorrectAnswer { get; set; }

    [JsonPropertyName("explanation")]
    public string Explanation { get; set; } = "";

    [JsonPropertyName("mediaUrls")]
    public object? MediaUrls { get; set; }

    [JsonPropertyName("tags")]
    public string[] Tags { get; set; } = [];

    [JsonPropertyName("isActive")]
    public bool IsActive { get; set; } = true;

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";

    [JsonPropertyName("updatedId")]
    public string UpdatedId { get; set; } = "";

    [JsonPropertyName("updatedDate")]
    public string UpdatedDate { get; set; } = "";

    [JsonPropertyName("createdAt")]
    public string CreatedAt { get; set; } = "";

    [JsonPropertyName("updatedAt")]
    public string UpdatedAt { get; set; } = "";

    [JsonPropertyName("deletedAt")]
    public string? DeletedAt { get; set; }
}

public sealed class TrainingAssessment
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("programId")]
    public string? ProgramId { get; set; }

    [JsonPropertyName("contentId")]
    public string? ContentId { get; set; }

    [JsonPropertyName("learningPathItemId")]
    public string? LearningPathItemId { get; set; }

    [JsonPropertyName("title")]
    public string Title { get; set; } = "";

    [JsonPropertyName("description")]
    public string Description { get; set; } = "";

    [JsonPropertyName("assessmentType")]
    public string AssessmentType { get; set; } = "quiz";

    [JsonPropertyName("passingScore")]
    public int PassingScore { get; set; } = 70;

    [JsonPropertyName("maxAttempts")]
    public int MaxAttempts { get; set; } = 3;

    [JsonPropertyName("cooldownMinutes")]
    public int? CooldownMinutes { get; set; }

    [JsonPropertyName("timeLimitMinutes")]
    public int? TimeLimitMinutes { get; set; }

    [JsonPropertyName("randomizeQuestions")]
    public bool RandomizeQuestions { get; set; } = true;

    [JsonPropertyName("randomizeOptions")]
    public bool RandomizeOptions { get; set; } = true;

    [JsonPropertyName("showResultsImmediately")]
    public bool ShowResultsImmediately { get; set; } = true;

    [JsonPropertyName("allowReview")]
    public bool AllowReview { get; set; } = true;

    [JsonPropertyName("requireProctoring")]
    public bool RequireProctoring { get; set; } = false;

    [JsonPropertyName("proctoringConfig")]
    public object? ProctoringConfig { get; set; }

    [JsonPropertyName("questionSelection")]
    public object? QuestionSelection { get; set; }

    [JsonPropertyName("isActive")]
    public bool IsActive { get; set; } = true;

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";

    [JsonPropertyName("updatedId")]
    public string UpdatedId { get; set; } = "";

    [JsonPropertyName("updatedDate")]
    public string UpdatedDate { get; set; } = "";

    [JsonPropertyName("createdAt")]
    public string CreatedAt { get; set; } = "";

    [JsonPropertyName("updatedAt")]
    public string UpdatedAt { get; set; } = "";

    [JsonPropertyName("deletedAt")]
    public string? DeletedAt { get; set; }
}

public sealed class TrainingAssessmentQuestion
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("assessmentId")]
    public string AssessmentId { get; set; } = "";

    [JsonPropertyName("questionId")]
    public string QuestionId { get; set; } = "";

    [JsonPropertyName("sortOrder")]
    public int SortOrder { get; set; } = 0;

    [JsonPropertyName("pointsOverride")]
    public int? PointsOverride { get; set; }

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";

    [JsonPropertyName("updatedId")]
    public string UpdatedId { get; set; } = "";

    [JsonPropertyName("updatedDate")]
    public string UpdatedDate { get; set; } = "";

    [JsonPropertyName("createdAt")]
    public string CreatedAt { get; set; } = "";

    [JsonPropertyName("updatedAt")]
    public string UpdatedAt { get; set; } = "";

    [JsonPropertyName("deletedAt")]
    public string? DeletedAt { get; set; }
}

// Assessment Attempts & Proctoring
public sealed class TrainingAssessmentAttempt
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("assessmentId")]
    public string AssessmentId { get; set; } = "";

    [JsonPropertyName("userId")]
    public string UserId { get; set; } = "";

    [JsonPropertyName("enrollmentId")]
    public string? EnrollmentId { get; set; }

    [JsonPropertyName("learningPathItemId")]
    public string? LearningPathItemId { get; set; }

    [JsonPropertyName("status")]
    public string Status { get; set; } = "in_progress";

    [JsonPropertyName("attemptNumber")]
    public int AttemptNumber { get; set; } = 1;

    [JsonPropertyName("startedAt")]
    public string? StartedAt { get; set; }

    [JsonPropertyName("submittedAt")]
    public string? SubmittedAt { get; set; }

    [JsonPropertyName("completedAt")]
    public string? CompletedAt { get; set; }

    [JsonPropertyName("timeSpentSeconds")]
    public int? TimeSpentSeconds { get; set; }

    [JsonPropertyName("score")]
    public decimal? Score { get; set; }

    [JsonPropertyName("maxScore")]
    public decimal? MaxScore { get; set; }

    [JsonPropertyName("passed")]
    public bool? Passed { get; set; }

    [JsonPropertyName("answers")]
    public object? Answers { get; set; }

    [JsonPropertyName("proctoringData")]
    public object? ProctoringData { get; set; }

    [JsonPropertyName("tabSwitches")]
    public int TabSwitches { get; set; } = 0;

    [JsonPropertyName("focusLossCount")]
    public int FocusLossCount { get; set; } = 0;

    [JsonPropertyName("ipAddress")]
    public string? IpAddress { get; set; }

    [JsonPropertyName("userAgent")]
    public string? UserAgent { get; set; }

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";

    [JsonPropertyName("updatedId")]
    public string UpdatedId { get; set; } = "";

    [JsonPropertyName("updatedDate")]
    public string UpdatedDate { get; set; } = "";

    [JsonPropertyName("createdAt")]
    public string CreatedAt { get; set; } = "";

    [JsonPropertyName("updatedAt")]
    public string UpdatedAt { get; set; } = "";

    [JsonPropertyName("deletedAt")]
    public string? DeletedAt { get; set; }
}

public sealed class TrainingProctoringEvent
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("attemptId")]
    public string AttemptId { get; set; } = "";

    [JsonPropertyName("eventType")]
    public string EventType { get; set; } = "";

    [JsonPropertyName("eventData")]
    public object? EventData { get; set; }

    [JsonPropertyName("severity")]
    public string Severity { get; set; } = "low";

    [JsonPropertyName("timestamp")]
    public string Timestamp { get; set; } = "";

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";
}

// Enhanced Certificates
public sealed class TrainingCertificateEnhanced
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("enrollmentId")]
    public string EnrollmentId { get; set; } = "";

    [JsonPropertyName("assessmentAttemptId")]
    public string? AssessmentAttemptId { get; set; }

    [JsonPropertyName("certificateNo")]
    public string CertificateNo { get; set; } = "";

    [JsonPropertyName("qrCodeData")]
    public string QrCodeData { get; set; } = "";

    [JsonPropertyName("qrCodeImage")]
    public byte[]? QrCodeImage { get; set; }

    [JsonPropertyName("issuedAt")]
    public string? IssuedAt { get; set; }

    [JsonPropertyName("expiresAt")]
    public string? ExpiresAt { get; set; }

    [JsonPropertyName("templateId")]
    public string? TemplateId { get; set; }

    [JsonPropertyName("recipientName")]
    public string RecipientName { get; set; } = "";

    [JsonPropertyName("recipientEmail")]
    public string? RecipientEmail { get; set; }

    [JsonPropertyName("courseTitle")]
    public string CourseTitle { get; set; } = "";

    [JsonPropertyName("courseCategory")]
    public string? CourseCategory { get; set; }

    [JsonPropertyName("completionDate")]
    public string CompletionDate { get; set; } = "";

    [JsonPropertyName("totalHours")]
    public decimal? TotalHours { get; set; }

    [JsonPropertyName("score")]
    public decimal? Score { get; set; }

    [JsonPropertyName("grade")]
    public string? Grade { get; set; }

    [JsonPropertyName("digitalSignature")]
    public string? DigitalSignature { get; set; }

    [JsonPropertyName("signatureAlgorithm")]
    public string SignatureAlgorithm { get; set; } = "RSA-SHA256";

    [JsonPropertyName("verificationUrl")]
    public string VerificationUrl { get; set; } = "";

    [JsonPropertyName("isRevoked")]
    public bool IsRevoked { get; set; } = false;

    [JsonPropertyName("revokedAt")]
    public string? RevokedAt { get; set; }

    [JsonPropertyName("revokedReason")]
    public string? RevokedReason { get; set; }

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";

    [JsonPropertyName("updatedId")]
    public string UpdatedId { get; set; } = "";

    [JsonPropertyName("updatedDate")]
    public string UpdatedDate { get; set; } = "";

    [JsonPropertyName("createdAt")]
    public string CreatedAt { get; set; } = "";

    [JsonPropertyName("updatedAt")]
    public string UpdatedAt { get; set; } = "";

    [JsonPropertyName("deletedAt")]
    public string? DeletedAt { get; set; }
}

public sealed class TrainingCertificateTemplate
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("code")]
    public string Code { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("description")]
    public string Description { get; set; } = "";

    [JsonPropertyName("templateHtml")]
    public string TemplateHtml { get; set; } = "";

    [JsonPropertyName("templateCss")]
    public string? TemplateCss { get; set; }

    [JsonPropertyName("variables")]
    public object? Variables { get; set; }

    [JsonPropertyName("qrPosition")]
    public object? QrPosition { get; set; }

    [JsonPropertyName("signaturePosition")]
    public object? SignaturePosition { get; set; }

    [JsonPropertyName("isDefault")]
    public bool IsDefault { get; set; } = false;

    [JsonPropertyName("isActive")]
    public bool IsActive { get; set; } = true;

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";

    [JsonPropertyName("updatedId")]
    public string UpdatedId { get; set; } = "";

    [JsonPropertyName("updatedDate")]
    public string UpdatedDate { get; set; } = "";

    [JsonPropertyName("createdAt")]
    public string CreatedAt { get; set; } = "";

    [JsonPropertyName("updatedAt")]
    public string UpdatedAt { get; set; } = "";

    [JsonPropertyName("deletedAt")]
    public string? DeletedAt { get; set; }
}

// ILT & Virtual Classroom
public sealed class TrainingIltSession
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("programId")]
    public string ProgramId { get; set; } = "";

    [JsonPropertyName("title")]
    public string Title { get; set; } = "";

    [JsonPropertyName("description")]
    public string Description { get; set; } = "";

    [JsonPropertyName("sessionType")]
    public string SessionType { get; set; } = "classroom";

    [JsonPropertyName("trainerId")]
    public string? TrainerId { get; set; }

    [JsonPropertyName("externalTrainerName")]
    public string? ExternalTrainerName { get; set; }

    [JsonPropertyName("externalTrainerEmail")]
    public string? ExternalTrainerEmail { get; set; }

    [JsonPropertyName("externalTrainerPhone")]
    public string? ExternalTrainerPhone { get; set; }

    [JsonPropertyName("venueId")]
    public string? VenueId { get; set; }

    [JsonPropertyName("virtualMeetingUrl")]
    public string? VirtualMeetingUrl { get; set; }

    [JsonPropertyName("virtualMeetingProvider")]
    public string? VirtualMeetingProvider { get; set; }

    [JsonPropertyName("virtualMeetingId")]
    public string? VirtualMeetingId { get; set; }

    [JsonPropertyName("virtualMeetingPassword")]
    public string? VirtualMeetingPassword { get; set; }

    [JsonPropertyName("scheduledStart")]
    public string ScheduledStart { get; set; } = "";

    [JsonPropertyName("scheduledEnd")]
    public string ScheduledEnd { get; set; } = "";

    [JsonPropertyName("timezone")]
    public string Timezone { get; set; } = "UTC";

    [JsonPropertyName("maxCapacity")]
    public int MaxCapacity { get; set; } = 30;

    [JsonPropertyName("waitlistEnabled")]
    public bool WaitlistEnabled { get; set; } = true;

    [JsonPropertyName("waitlistCapacity")]
    public int? WaitlistCapacity { get; set; }

    [JsonPropertyName("checkInMethod")]
    public string CheckInMethod { get; set; } = "qr";

    [JsonPropertyName("requiresApproval")]
    public bool RequiresApproval { get; set; } = false;

    [JsonPropertyName("approvalWorkflowId")]
    public string? ApprovalWorkflowId { get; set; }

    [JsonPropertyName("costPerAttendee")]
    public decimal CostPerAttendee { get; set; } = 0;

    [JsonPropertyName("budgetCode")]
    public string? BudgetCode { get; set; }

    [JsonPropertyName("status")]
    public string Status { get; set; } = "scheduled";

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";

    [JsonPropertyName("updatedId")]
    public string UpdatedId { get; set; } = "";

    [JsonPropertyName("updatedDate")]
    public string UpdatedDate { get; set; } = "";

    [JsonPropertyName("createdAt")]
    public string CreatedAt { get; set; } = "";

    [JsonPropertyName("updatedAt")]
    public string UpdatedAt { get; set; } = "";

    [JsonPropertyName("deletedAt")]
    public string? DeletedAt { get; set; }
}

public sealed class TrainingVenue
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("code")]
    public string Code { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("address")]
    public string? Address { get; set; }

    [JsonPropertyName("city")]
    public string? City { get; set; }

    [JsonPropertyName("state")]
    public string? State { get; set; }

    [JsonPropertyName("country")]
    public string? Country { get; set; }

    [JsonPropertyName("postalCode")]
    public string? PostalCode { get; set; }

    [JsonPropertyName("capacity")]
    public int Capacity { get; set; } = 30;

    [JsonPropertyName("facilities")]
    public object? Facilities { get; set; }

    [JsonPropertyName("locationCoords")]
    public object? LocationCoords { get; set; }

    [JsonPropertyName("isActive")]
    public bool IsActive { get; set; } = true;

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";

    [JsonPropertyName("updatedId")]
    public string UpdatedId { get; set; } = "";

    [JsonPropertyName("updatedDate")]
    public string UpdatedDate { get; set; } = "";

    [JsonPropertyName("createdAt")]
    public string CreatedAt { get; set; } = "";

    [JsonPropertyName("updatedAt")]
    public string UpdatedAt { get; set; } = "";

    [JsonPropertyName("deletedAt")]
    public string? DeletedAt { get; set; }
}

public sealed class TrainingTrainer
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("userId")]
    public string? UserId { get; set; }

    [JsonPropertyName("employeeId")]
    public string? EmployeeId { get; set; }

    [JsonPropertyName("firstName")]
    public string FirstName { get; set; } = "";

    [JsonPropertyName("lastName")]
    public string LastName { get; set; } = "";

    [JsonPropertyName("email")]
    public string? Email { get; set; }

    [JsonPropertyName("phone")]
    public string? Phone { get; set; }

    [JsonPropertyName("department")]
    public string? Department { get; set; }

    [JsonPropertyName("designation")]
    public string? Designation { get; set; }

    [JsonPropertyName("expertiseAreas")]
    public string[] ExpertiseAreas { get; set; } = [];

    [JsonPropertyName("certifications")]
    public object? Certifications { get; set; }

    [JsonPropertyName("hourlyRate")]
    public decimal? HourlyRate { get; set; }

    [JsonPropertyName("currency")]
    public string Currency { get; set; } = "INR";

    [JsonPropertyName("isInternal")]
    public bool IsInternal { get; set; } = true;

    [JsonPropertyName("isActive")]
    public bool IsActive { get; set; } = true;

    [JsonPropertyName("rating")]
    public decimal Rating { get; set; } = 0;

    [JsonPropertyName("totalSessions")]
    public int TotalSessions { get; set; } = 0;

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";

    [JsonPropertyName("updatedId")]
    public string UpdatedId { get; set; } = "";

    [JsonPropertyName("updatedDate")]
    public string UpdatedDate { get; set; } = "";

    [JsonPropertyName("createdAt")]
    public string CreatedAt { get; set; } = "";

    [JsonPropertyName("updatedAt")]
    public string UpdatedAt { get; set; } = "";

    [JsonPropertyName("deletedAt")]
    public string? DeletedAt { get; set; }
}

public sealed class TrainingIltRegistration
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("iltSessionId")]
    public string IltSessionId { get; set; } = "";

    [JsonPropertyName("userId")]
    public string UserId { get; set; } = "";

    [JsonPropertyName("candidateName")]
    public string CandidateName { get; set; } = "";

    [JsonPropertyName("candidateEmail")]
    public string? CandidateEmail { get; set; }

    [JsonPropertyName("status")]
    public string Status { get; set; } = "registered";

    [JsonPropertyName("registeredAt")]
    public string? RegisteredAt { get; set; }

    [JsonPropertyName("approvedAt")]
    public string? ApprovedAt { get; set; }

    [JsonPropertyName("approvedBy")]
    public string? ApprovedBy { get; set; }

    [JsonPropertyName("checkedInAt")]
    public string? CheckedInAt { get; set; }

    [JsonPropertyName("checkedOutAt")]
    public string? CheckedOutAt { get; set; }

    [JsonPropertyName("attendanceStatus")]
    public string AttendanceStatus { get; set; } = "pending";

    [JsonPropertyName("feedbackRating")]
    public int? FeedbackRating { get; set; }

    [JsonPropertyName("feedbackComments")]
    public string? FeedbackComments { get; set; }

    [JsonPropertyName("nominationId")]
    public string? NominationId { get; set; }

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";

    [JsonPropertyName("updatedId")]
    public string UpdatedId { get; set; } = "";

    [JsonPropertyName("updatedDate")]
    public string UpdatedDate { get; set; } = "";

    [JsonPropertyName("createdAt")]
    public string CreatedAt { get; set; } = "";

    [JsonPropertyName("updatedAt")]
    public string UpdatedAt { get; set; } = "";

    [JsonPropertyName("deletedAt")]
    public string? DeletedAt { get; set; }
}

public sealed class TrainingAttendanceLog
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("registrationId")]
    public string RegistrationId { get; set; } = "";

    [JsonPropertyName("iltSessionId")]
    public string IltSessionId { get; set; } = "";

    [JsonPropertyName("userId")]
    public string UserId { get; set; } = "";

    [JsonPropertyName("checkInTime")]
    public string? CheckInTime { get; set; }

    [JsonPropertyName("checkOutTime")]
    public string? CheckOutTime { get; set; }

    [JsonPropertyName("checkInMethod")]
    public string? CheckInMethod { get; set; }

    [JsonPropertyName("locationData")]
    public object? LocationData { get; set; }

    [JsonPropertyName("deviceInfo")]
    public object? DeviceInfo { get; set; }

    [JsonPropertyName("ipAddress")]
    public string? IpAddress { get; set; }

    [JsonPropertyName("durationMinutes")]
    public int? DurationMinutes { get; set; }

    [JsonPropertyName("isVerified")]
    public bool IsVerified { get; set; } = false;

    [JsonPropertyName("verifiedBy")]
    public string? VerifiedBy { get; set; }

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";
}

// Nominations & Approval Workflows
public sealed class TrainingApprovalWorkflow
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("code")]
    public string Code { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("description")]
    public string Description { get; set; } = "";

    [JsonPropertyName("workflowType")]
    public string WorkflowType { get; set; } = "nomination";

    [JsonPropertyName("steps")]
    public object? Steps { get; set; }

    [JsonPropertyName("isActive")]
    public bool IsActive { get; set; } = true;

    [JsonPropertyName("isDefault")]
    public bool IsDefault { get; set; } = false;

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";

    [JsonPropertyName("updatedId")]
    public string UpdatedId { get; set; } = "";

    [JsonPropertyName("updatedDate")]
    public string UpdatedDate { get; set; } = "";

    [JsonPropertyName("createdAt")]
    public string CreatedAt { get; set; } = "";

    [JsonPropertyName("updatedAt")]
    public string UpdatedAt { get; set; } = "";

    [JsonPropertyName("deletedAt")]
    public string? DeletedAt { get; set; }
}

public sealed class TrainingNomination
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("workflowId")]
    public string? WorkflowId { get; set; }

    [JsonPropertyName("userId")]
    public string UserId { get; set; } = "";

    [JsonPropertyName("nominatorId")]
    public string? NominatorId { get; set; }

    [JsonPropertyName("programId")]
    public string? ProgramId { get; set; }

    [JsonPropertyName("iltSessionId")]
    public string? IltSessionId { get; set; }

    [JsonPropertyName("externalTrainingName")]
    public string? ExternalTrainingName { get; set; }

    [JsonPropertyName("externalProvider")]
    public string? ExternalProvider { get; set; }

    [JsonPropertyName("externalUrl")]
    public string? ExternalUrl { get; set; }

    [JsonPropertyName("startDate")]
    public string? StartDate { get; set; }

    [JsonPropertyName("endDate")]
    public string? EndDate { get; set; }

    [JsonPropertyName("estimatedCost")]
    public decimal? EstimatedCost { get; set; }

    [JsonPropertyName("currency")]
    public string Currency { get; set; } = "INR";

    [JsonPropertyName("costCenter")]
    public string? CostCenter { get; set; }

    [JsonPropertyName("budgetCode")]
    public string? BudgetCode { get; set; }

    [JsonPropertyName("justification")]
    public string Justification { get; set; } = "";

    [JsonPropertyName("expectedOutcomes")]
    public string ExpectedOutcomes { get; set; } = "";

    [JsonPropertyName("status")]
    public string Status { get; set; } = "draft";

    [JsonPropertyName("currentStep")]
    public int CurrentStep { get; set; } = 0;

    [JsonPropertyName("approvalData")]
    public object? ApprovalData { get; set; }

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";

    [JsonPropertyName("updatedId")]
    public string UpdatedId { get; set; } = "";

    [JsonPropertyName("updatedDate")]
    public string UpdatedDate { get; set; } = "";

    [JsonPropertyName("createdAt")]
    public string CreatedAt { get; set; } = "";

    [JsonPropertyName("updatedAt")]
    public string UpdatedAt { get; set; } = "";

    [JsonPropertyName("deletedAt")]
    public string? DeletedAt { get; set; }
}

public sealed class TrainingNominationApproval
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("nominationId")]
    public string NominationId { get; set; } = "";

    [JsonPropertyName("stepIndex")]
    public int StepIndex { get; set; } = 0;

    [JsonPropertyName("approverId")]
    public string ApproverId { get; set; } = "";

    [JsonPropertyName("approverRole")]
    public string? ApproverRole { get; set; }

    [JsonPropertyName("action")]
    public string Action { get; set; } = "";

    [JsonPropertyName("comments")]
    public string Comments { get; set; } = "";

    [JsonPropertyName("actedAt")]
    public string ActedAt { get; set; } = "";

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";
}

// Competencies & Skills
public sealed class TrainingCompetency
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("code")]
    public string Code { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("description")]
    public string Description { get; set; } = "";

    [JsonPropertyName("category")]
    public string Category { get; set; } = "";

    [JsonPropertyName("proficiencyLevels")]
    public object? ProficiencyLevels { get; set; }

    [JsonPropertyName("isActive")]
    public bool IsActive { get; set; } = true;

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";

    [JsonPropertyName("updatedId")]
    public string UpdatedId { get; set; } = "";

    [JsonPropertyName("updatedDate")]
    public string UpdatedDate { get; set; } = "";

    [JsonPropertyName("createdAt")]
    public string CreatedAt { get; set; } = "";

    [JsonPropertyName("updatedAt")]
    public string UpdatedAt { get; set; } = "";

    [JsonPropertyName("deletedAt")]
    public string? DeletedAt { get; set; }
}

public sealed class TrainingRoleCompetency
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("roleCode")]
    public string RoleCode { get; set; } = "";

    [JsonPropertyName("roleName")]
    public string RoleName { get; set; } = "";

    [JsonPropertyName("competencyId")]
    public string CompetencyId { get; set; } = "";

    [JsonPropertyName("targetProficiency")]
    public string TargetProficiency { get; set; } = "";

    [JsonPropertyName("weight")]
    public decimal Weight { get; set; } = 1.0m;

    [JsonPropertyName("isMandatory")]
    public bool IsMandatory { get; set; } = true;

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";

    [JsonPropertyName("updatedId")]
    public string UpdatedId { get; set; } = "";

    [JsonPropertyName("updatedDate")]
    public string UpdatedDate { get; set; } = "";

    [JsonPropertyName("createdAt")]
    public string CreatedAt { get; set; } = "";

    [JsonPropertyName("updatedAt")]
    public string UpdatedAt { get; set; } = "";

    [JsonPropertyName("deletedAt")]
    public string? DeletedAt { get; set; }
}

public sealed class TrainingUserCompetency
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("userId")]
    public string UserId { get; set; } = "";

    [JsonPropertyName("competencyId")]
    public string CompetencyId { get; set; } = "";

    [JsonPropertyName("currentProficiency")]
    public string CurrentProficiency { get; set; } = "";

    [JsonPropertyName("assessedBy")]
    public string? AssessedBy { get; set; }

    [JsonPropertyName("assessedAt")]
    public string? AssessedAt { get; set; }

    [JsonPropertyName("evidence")]
    public object? Evidence { get; set; }

    [JsonPropertyName("verified")]
    public bool Verified { get; set; } = false;

    [JsonPropertyName("verifiedBy")]
    public string? VerifiedBy { get; set; }

    [JsonPropertyName("verifiedAt")]
    public string? VerifiedAt { get; set; }

    [JsonPropertyName("source")]
    public string Source { get; set; } = "self";

    [JsonPropertyName("expiresAt")]
    public string? ExpiresAt { get; set; }

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";

    [JsonPropertyName("updatedId")]
    public string UpdatedId { get; set; } = "";

    [JsonPropertyName("updatedDate")]
    public string UpdatedDate { get; set; } = "";

    [JsonPropertyName("createdAt")]
    public string CreatedAt { get; set; } = "";

    [JsonPropertyName("updatedAt")]
    public string UpdatedAt { get; set; } = "";

    [JsonPropertyName("deletedAt")]
    public string? DeletedAt { get; set; }
}

public sealed class TrainingSkillGap
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("userId")]
    public string UserId { get; set; } = "";

    [JsonPropertyName("roleCode")]
    public string RoleCode { get; set; } = "";

    [JsonPropertyName("competencyId")]
    public string CompetencyId { get; set; } = "";

    [JsonPropertyName("targetProficiency")]
    public string TargetProficiency { get; set; } = "";

    [JsonPropertyName("currentProficiency")]
    public string? CurrentProficiency { get; set; }

    [JsonPropertyName("gapLevel")]
    public string GapLevel { get; set; } = "";

    [JsonPropertyName("recommendedTrainingIds")]
    public string[] RecommendedTrainingIds { get; set; } = [];

    [JsonPropertyName("recommendedLearningPathIds")]
    public string[] RecommendedLearningPathIds { get; set; } = [];

    [JsonPropertyName("priority")]
    public int Priority { get; set; } = 1;

    [JsonPropertyName("status")]
    public string Status { get; set; } = "identified";

    [JsonPropertyName("identifiedAt")]
    public string? IdentifiedAt { get; set; }

    [JsonPropertyName("resolvedAt")]
    public string? ResolvedAt { get; set; }

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";

    [JsonPropertyName("updatedId")]
    public string UpdatedId { get; set; } = "";

    [JsonPropertyName("updatedDate")]
    public string UpdatedDate { get; set; } = "";

    [JsonPropertyName("createdAt")]
    public string CreatedAt { get; set; } = "";

    [JsonPropertyName("updatedAt")]
    public string UpdatedAt { get; set; } = "";

    [JsonPropertyName("deletedAt")]
    public string? DeletedAt { get; set; }
}

// Budget & Vendors
public sealed class TrainingBudget
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("code")]
    public string Code { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("fiscalYear")]
    public string FiscalYear { get; set; } = "";

    [JsonPropertyName("department")]
    public string? Department { get; set; }

    [JsonPropertyName("costCenter")]
    public string? CostCenter { get; set; }

    [JsonPropertyName("allocatedAmount")]
    public decimal AllocatedAmount { get; set; } = 0;

    [JsonPropertyName("currency")]
    public string Currency { get; set; } = "INR";

    [JsonPropertyName("spentAmount")]
    public decimal SpentAmount { get; set; } = 0;

    [JsonPropertyName("committedAmount")]
    public decimal CommittedAmount { get; set; } = 0;

    [JsonPropertyName("periodStart")]
    public string PeriodStart { get; set; } = "";

    [JsonPropertyName("periodEnd")]
    public string PeriodEnd { get; set; } = "";

    [JsonPropertyName("status")]
    public string Status { get; set; } = "active";

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";

    [JsonPropertyName("updatedId")]
    public string UpdatedId { get; set; } = "";

    [JsonPropertyName("updatedDate")]
    public string UpdatedDate { get; set; } = "";

    [JsonPropertyName("createdAt")]
    public string CreatedAt { get; set; } = "";

    [JsonPropertyName("updatedAt")]
    public string UpdatedAt { get; set; } = "";

    [JsonPropertyName("deletedAt")]
    public string? DeletedAt { get; set; }
}

public sealed class TrainingCost
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("budgetId")]
    public string BudgetId { get; set; } = "";

    [JsonPropertyName("programId")]
    public string? ProgramId { get; set; }

    [JsonPropertyName("iltSessionId")]
    public string? IltSessionId { get; set; }

    [JsonPropertyName("nominationId")]
    public string? NominationId { get; set; }

    [JsonPropertyName("costCategory")]
    public string CostCategory { get; set; } = "";

    [JsonPropertyName("vendorId")]
    public string? VendorId { get; set; }

    [JsonPropertyName("description")]
    public string Description { get; set; } = "";

    [JsonPropertyName("amount")]
    public decimal Amount { get; set; } = 0;

    [JsonPropertyName("currency")]
    public string Currency { get; set; } = "INR";

    [JsonPropertyName("exchangeRate")]
    public decimal ExchangeRate { get; set; } = 1;

    [JsonPropertyName("amountBaseCurrency")]
    public decimal AmountBaseCurrency { get; set; } = 0;

    [JsonPropertyName("costDate")]
    public string CostDate { get; set; } = "";

    [JsonPropertyName("invoiceNumber")]
    public string? InvoiceNumber { get; set; }

    [JsonPropertyName("invoiceDate")]
    public string? InvoiceDate { get; set; }

    [JsonPropertyName("paymentStatus")]
    public string PaymentStatus { get; set; } = "pending";

    [JsonPropertyName("approvedBy")]
    public string? ApprovedBy { get; set; }

    [JsonPropertyName("approvedAt")]
    public string? ApprovedAt { get; set; }

    [JsonPropertyName("paidAt")]
    public string? PaidAt { get; set; }

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";

    [JsonPropertyName("updatedId")]
    public string UpdatedId { get; set; } = "";

    [JsonPropertyName("updatedDate")]
    public string UpdatedDate { get; set; } = "";

    [JsonPropertyName("createdAt")]
    public string CreatedAt { get; set; } = "";

    [JsonPropertyName("updatedAt")]
    public string UpdatedAt { get; set; } = "";

    [JsonPropertyName("deletedAt")]
    public string? DeletedAt { get; set; }
}

public sealed class TrainingVendor
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("code")]
    public string Code { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("legalName")]
    public string? LegalName { get; set; }

    [JsonPropertyName("contactPerson")]
    public string? ContactPerson { get; set; }

    [JsonPropertyName("email")]
    public string? Email { get; set; }

    [JsonPropertyName("phone")]
    public string? Phone { get; set; }

    [JsonPropertyName("address")]
    public string? Address { get; set; }

    [JsonPropertyName("city")]
    public string? City { get; set; }

    [JsonPropertyName("state")]
    public string? State { get; set; }

    [JsonPropertyName("country")]
    public string? Country { get; set; }

    [JsonPropertyName("postalCode")]
    public string? PostalCode { get; set; }

    [JsonPropertyName("taxId")]
    public string? TaxId { get; set; }

    [JsonPropertyName("gstNumber")]
    public string? GstNumber { get; set; }

    [JsonPropertyName("website")]
    public string? Website { get; set; }

    [JsonPropertyName("specializations")]
    public string[] Specializations { get; set; } = [];

    [JsonPropertyName("certifications")]
    public object? Certifications { get; set; }

    [JsonPropertyName("rating")]
    public decimal Rating { get; set; } = 0;

    [JsonPropertyName("totalEngagements")]
    public int TotalEngagements { get; set; } = 0;

    [JsonPropertyName("preferredPaymentTerms")]
    public string? PreferredPaymentTerms { get; set; }

    [JsonPropertyName("isApproved")]
    public bool IsApproved { get; set; } = false;

    [JsonPropertyName("isActive")]
    public bool IsActive { get; set; } = true;

    [JsonPropertyName("blacklisted")]
    public bool Blacklisted { get; set; } = false;

    [JsonPropertyName("blacklistReason")]
    public string? BlacklistReason { get; set; }

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";

    [JsonPropertyName("updatedId")]
    public string UpdatedId { get; set; } = "";

    [JsonPropertyName("updatedDate")]
    public string UpdatedDate { get; set; } = "";

    [JsonPropertyName("createdAt")]
    public string CreatedAt { get; set; } = "";

    [JsonPropertyName("updatedAt")]
    public string UpdatedAt { get; set; } = "";

    [JsonPropertyName("deletedAt")]
    public string? DeletedAt { get; set; }
}

public sealed class TrainingVendorContract
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("vendorId")]
    public string VendorId { get; set; } = "";

    [JsonPropertyName("contractNumber")]
    public string ContractNumber { get; set; } = "";

    [JsonPropertyName("title")]
    public string Title { get; set; } = "";

    [JsonPropertyName("description")]
    public string Description { get; set; } = "";

    [JsonPropertyName("startDate")]
    public string StartDate { get; set; } = "";

    [JsonPropertyName("endDate")]
    public string? EndDate { get; set; }

    [JsonPropertyName("contractValue")]
    public decimal? ContractValue { get; set; }

    [JsonPropertyName("currency")]
    public string Currency { get; set; } = "INR";

    [JsonPropertyName("paymentSchedule")]
    public object? PaymentSchedule { get; set; }

    [JsonPropertyName("termsConditions")]
    public string TermsConditions { get; set; } = "";

    [JsonPropertyName("status")]
    public string Status { get; set; } = "active";

    [JsonPropertyName("signedByVendorAt")]
    public string? SignedByVendorAt { get; set; }

    [JsonPropertyName("signedByCompanyAt")]
    public string? SignedByCompanyAt { get; set; }

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";

    [JsonPropertyName("updatedId")]
    public string UpdatedId { get; set; } = "";

    [JsonPropertyName("updatedDate")]
    public string UpdatedDate { get; set; } = "";

    [JsonPropertyName("createdAt")]
    public string CreatedAt { get; set; } = "";

    [JsonPropertyName("updatedAt")]
    public string UpdatedAt { get; set; } = "";

    [JsonPropertyName("deletedAt")]
    public string? DeletedAt { get; set; }
}

// Gamification
public sealed class TrainingBadge
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("code")]
    public string Code { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("description")]
    public string Description { get; set; } = "";

    [JsonPropertyName("iconUrl")]
    public string? IconUrl { get; set; }

    [JsonPropertyName("imageUrl")]
    public string? ImageUrl { get; set; }

    [JsonPropertyName("badgeType")]
    public string BadgeType { get; set; } = "achievement";

    [JsonPropertyName("criteria")]
    public object? Criteria { get; set; }

    [JsonPropertyName("pointsReward")]
    public int PointsReward { get; set; } = 0;

    [JsonPropertyName("isActive")]
    public bool IsActive { get; set; } = true;

    [JsonPropertyName("isSecret")]
    public bool IsSecret { get; set; } = false;

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";

    [JsonPropertyName("updatedId")]
    public string UpdatedId { get; set; } = "";

    [JsonPropertyName("updatedDate")]
    public string UpdatedDate { get; set; } = "";

    [JsonPropertyName("createdAt")]
    public string CreatedAt { get; set; } = "";

    [JsonPropertyName("updatedAt")]
    public string UpdatedAt { get; set; } = "";

    [JsonPropertyName("deletedAt")]
    public string? DeletedAt { get; set; }
}

public sealed class TrainingUserBadge
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("userId")]
    public string UserId { get; set; } = "";

    [JsonPropertyName("badgeId")]
    public string BadgeId { get; set; } = "";

    [JsonPropertyName("earnedAt")]
    public string? EarnedAt { get; set; }

    [JsonPropertyName("earnedThrough")]
    public object? EarnedThrough { get; set; }

    [JsonPropertyName("isDisplayed")]
    public bool IsDisplayed { get; set; } = true;

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";

    [JsonPropertyName("updatedId")]
    public string UpdatedId { get; set; } = "";

    [JsonPropertyName("updatedDate")]
    public string UpdatedDate { get; set; } = "";

    [JsonPropertyName("createdAt")]
    public string CreatedAt { get; set; } = "";

    [JsonPropertyName("updatedAt")]
    public string UpdatedAt { get; set; } = "";

    [JsonPropertyName("deletedAt")]
    public string? DeletedAt { get; set; }
}

public sealed class TrainingUserPoints
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("userId")]
    public string UserId { get; set; } = "";

    [JsonPropertyName("points")]
    public int Points { get; set; } = 0;

    [JsonPropertyName("lifetimePoints")]
    public int LifetimePoints { get; set; } = 0;

    [JsonPropertyName("currentRank")]
    public int? CurrentRank { get; set; }

    [JsonPropertyName("lastCalculatedAt")]
    public string LastCalculatedAt { get; set; } = "";

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";

    [JsonPropertyName("updatedId")]
    public string UpdatedId { get; set; } = "";

    [JsonPropertyName("updatedDate")]
    public string UpdatedDate { get; set; } = "";

    [JsonPropertyName("createdAt")]
    public string CreatedAt { get; set; } = "";

    [JsonPropertyName("updatedAt")]
    public string UpdatedAt { get; set; } = "";

    [JsonPropertyName("deletedAt")]
    public string? DeletedAt { get; set; }
}

public sealed class TrainingPointTransaction
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("userId")]
    public string UserId { get; set; } = "";

    [JsonPropertyName("badgeId")]
    public string? BadgeId { get; set; }

    [JsonPropertyName("enrollmentId")]
    public string? EnrollmentId { get; set; }

    [JsonPropertyName("assessmentAttemptId")]
    public string? AssessmentAttemptId { get; set; }

    [JsonPropertyName("iltRegistrationId")]
    public string? IltRegistrationId { get; set; }

    [JsonPropertyName("transactionType")]
    public string TransactionType { get; set; } = "";

    [JsonPropertyName("points")]
    public int Points { get; set; } = 0;

    [JsonPropertyName("description")]
    public string Description { get; set; } = "";

    [JsonPropertyName("referenceId")]
    public string? ReferenceId { get; set; }

    [JsonPropertyName("referenceType")]
    public string? ReferenceType { get; set; }

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";
}

public sealed class TrainingLeaderboard
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("code")]
    public string Code { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("description")]
    public string Description { get; set; } = "";

    [JsonPropertyName("leaderboardType")]
    public string LeaderboardType { get; set; } = "global";

    [JsonPropertyName("scopeFilter")]
    public object? ScopeFilter { get; set; }

    [JsonPropertyName("periodType")]
    public string PeriodType { get; set; } = "all_time";

    [JsonPropertyName("periodStart")]
    public string? PeriodStart { get; set; }

    [JsonPropertyName("periodEnd")]
    public string? PeriodEnd { get; set; }

    [JsonPropertyName("metric")]
    public string Metric { get; set; } = "points";

    [JsonPropertyName("isActive")]
    public bool IsActive { get; set; } = true;

    [JsonPropertyName("refreshSchedule")]
    public string? RefreshSchedule { get; set; }

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";

    [JsonPropertyName("updatedId")]
    public string UpdatedId { get; set; } = "";

    [JsonPropertyName("updatedDate")]
    public string UpdatedDate { get; set; } = "";

    [JsonPropertyName("createdAt")]
    public string CreatedAt { get; set; } = "";

    [JsonPropertyName("updatedAt")]
    public string UpdatedAt { get; set; } = "";

    [JsonPropertyName("deletedAt")]
    public string? DeletedAt { get; set; }
}

public sealed class TrainingLeaderboardEntry
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("leaderboardId")]
    public string LeaderboardId { get; set; } = "";

    [JsonPropertyName("userId")]
    public string UserId { get; set; } = "";

    [JsonPropertyName("rank")]
    public int Rank { get; set; } = 0;

    [JsonPropertyName("score")]
    public decimal Score { get; set; } = 0;

    [JsonPropertyName("previousRank")]
    public int? PreviousRank { get; set; }

    [JsonPropertyName("calculatedAt")]
    public string CalculatedAt { get; set; } = "";

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";
}

// Organization Hierarchy
public sealed class TrainingTenantConfig
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("tenantName")]
    public string TenantName { get; set; } = "";

    [JsonPropertyName("displayName")]
    public string? DisplayName { get; set; }

    [JsonPropertyName("logoUrl")]
    public string? LogoUrl { get; set; }

    [JsonPropertyName("primaryColor")]
    public string PrimaryColor { get; set; } = "#1976d2";

    [JsonPropertyName("secondaryColor")]
    public string SecondaryColor { get; set; } = "#dc004e";

    [JsonPropertyName("timezone")]
    public string Timezone { get; set; } = "UTC";

    [JsonPropertyName("dateFormat")]
    public string DateFormat { get; set; } = "DD/MM/YYYY";

    [JsonPropertyName("timeFormat")]
    public string TimeFormat { get; set; } = "HH:mm";

    [JsonPropertyName("currency")]
    public string Currency { get; set; } = "INR";

    [JsonPropertyName("language")]
    public string Language { get; set; } = "en-US";

    [JsonPropertyName("supportedLanguages")]
    public string[] SupportedLanguages { get; set; } = ["en-US"];

    [JsonPropertyName("settings")]
    public object? Settings { get; set; }

    [JsonPropertyName("isActive")]
    public bool IsActive { get; set; } = true;

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";

    [JsonPropertyName("updatedId")]
    public string UpdatedId { get; set; } = "";

    [JsonPropertyName("updatedDate")]
    public string UpdatedDate { get; set; } = "";

    [JsonPropertyName("createdAt")]
    public string CreatedAt { get; set; } = "";

    [JsonPropertyName("updatedAt")]
    public string UpdatedAt { get; set; } = "";

    [JsonPropertyName("deletedAt")]
    public string? DeletedAt { get; set; }
}

public sealed class TrainingCompany
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("code")]
    public string Code { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("legalName")]
    public string? LegalName { get; set; }

    [JsonPropertyName("registrationNumber")]
    public string? RegistrationNumber { get; set; }

    [JsonPropertyName("taxId")]
    public string? TaxId { get; set; }

    [JsonPropertyName("gstNumber")]
    public string? GstNumber { get; set; }

    [JsonPropertyName("addressLine1")]
    public string? AddressLine1 { get; set; }

    [JsonPropertyName("addressLine2")]
    public string? AddressLine2 { get; set; }

    [JsonPropertyName("city")]
    public string? City { get; set; }

    [JsonPropertyName("state")]
    public string? State { get; set; }

    [JsonPropertyName("country")]
    public string? Country { get; set; }

    [JsonPropertyName("postalCode")]
    public string? PostalCode { get; set; }

    [JsonPropertyName("phone")]
    public string? Phone { get; set; }

    [JsonPropertyName("email")]
    public string? Email { get; set; }

    [JsonPropertyName("website")]
    public string? Website { get; set; }

    [JsonPropertyName("logoUrl")]
    public string? LogoUrl { get; set; }

    [JsonPropertyName("parentCompanyId")]
    public string? ParentCompanyId { get; set; }

    [JsonPropertyName("isHeadOffice")]
    public bool IsHeadOffice { get; set; } = false;

    [JsonPropertyName("isActive")]
    public bool IsActive { get; set; } = true;

    [JsonPropertyName("settings")]
    public object? Settings { get; set; }

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";

    [JsonPropertyName("updatedId")]
    public string UpdatedId { get; set; } = "";

    [JsonPropertyName("updatedDate")]
    public string UpdatedDate { get; set; } = "";

    [JsonPropertyName("createdAt")]
    public string CreatedAt { get; set; } = "";

    [JsonPropertyName("updatedAt")]
    public string UpdatedAt { get; set; } = "";

    [JsonPropertyName("deletedAt")]
    public string? DeletedAt { get; set; }
}

public sealed class TrainingLocation
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("companyId")]
    public string CompanyId { get; set; } = "";

    [JsonPropertyName("code")]
    public string Code { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("locationType")]
    public string LocationType { get; set; } = "office";

    [JsonPropertyName("addressLine1")]
    public string? AddressLine1 { get; set; }

    [JsonPropertyName("addressLine2")]
    public string? AddressLine2 { get; set; }

    [JsonPropertyName("city")]
    public string? City { get; set; }

    [JsonPropertyName("state")]
    public string? State { get; set; }

    [JsonPropertyName("country")]
    public string? Country { get; set; }

    [JsonPropertyName("postalCode")]
    public string? PostalCode { get; set; }

    [JsonPropertyName("phone")]
    public string? Phone { get; set; }

    [JsonPropertyName("email")]
    public string? Email { get; set; }

    [JsonPropertyName("timezone")]
    public string Timezone { get; set; } = "UTC";

    [JsonPropertyName("capacity")]
    public int? Capacity { get; set; }

    [JsonPropertyName("facilities")]
    public object? Facilities { get; set; }

    [JsonPropertyName("locationCoords")]
    public object? LocationCoords { get; set; }

    [JsonPropertyName("parentLocationId")]
    public string? ParentLocationId { get; set; }

    [JsonPropertyName("isActive")]
    public bool IsActive { get; set; } = true;

    [JsonPropertyName("isVirtual")]
    public bool IsVirtual { get; set; } = false;

    [JsonPropertyName("settings")]
    public object? Settings { get; set; }

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";

    [JsonPropertyName("updatedId")]
    public string UpdatedId { get; set; } = "";

    [JsonPropertyName("updatedDate")]
    public string UpdatedDate { get; set; } = "";

    [JsonPropertyName("createdAt")]
    public string CreatedAt { get; set; } = "";

    [JsonPropertyName("updatedAt")]
    public string UpdatedAt { get; set; } = "";

    [JsonPropertyName("deletedAt")]
    public string? DeletedAt { get; set; }
}

public sealed class TrainingDepartment
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("companyId")]
    public string CompanyId { get; set; } = "";

    [JsonPropertyName("locationId")]
    public string? LocationId { get; set; }

    [JsonPropertyName("code")]
    public string Code { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("description")]
    public string Description { get; set; } = "";

    [JsonPropertyName("departmentType")]
    public string DepartmentType { get; set; } = "functional";

    [JsonPropertyName("costCenter")]
    public string? CostCenter { get; set; }

    [JsonPropertyName("budgetCode")]
    public string? BudgetCode { get; set; }

    [JsonPropertyName("managerUserId")]
    public string? ManagerUserId { get; set; }

    [JsonPropertyName("parentDepartmentId")]
    public string? ParentDepartmentId { get; set; }

    [JsonPropertyName("sortOrder")]
    public int SortOrder { get; set; } = 0;

    [JsonPropertyName("isActive")]
    public bool IsActive { get; set; } = true;

    [JsonPropertyName("settings")]
    public object? Settings { get; set; }

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";

    [JsonPropertyName("updatedId")]
    public string UpdatedId { get; set; } = "";

    [JsonPropertyName("updatedDate")]
    public string UpdatedDate { get; set; } = "";

    [JsonPropertyName("createdAt")]
    public string CreatedAt { get; set; } = "";

    [JsonPropertyName("updatedAt")]
    public string UpdatedAt { get; set; } = "";

    [JsonPropertyName("deletedAt")]
    public string? DeletedAt { get; set; }
}

public sealed class TrainingCategory
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("code")]
    public string Code { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("description")]
    public string Description { get; set; } = "";

    [JsonPropertyName("categoryType")]
    public string CategoryType { get; set; } = "training";

    [JsonPropertyName("parentCategoryId")]
    public string? ParentCategoryId { get; set; }

    [JsonPropertyName("icon")]
    public string? Icon { get; set; }

    [JsonPropertyName("color")]
    public string? Color { get; set; }

    [JsonPropertyName("sortOrder")]
    public int SortOrder { get; set; } = 0;

    [JsonPropertyName("isActive")]
    public bool IsActive { get; set; } = true;

    [JsonPropertyName("isSystem")]
    public bool IsSystem { get; set; } = false;

    [JsonPropertyName("settings")]
    public object? Settings { get; set; }

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";

    [JsonPropertyName("updatedId")]
    public string UpdatedId { get; set; } = "";

    [JsonPropertyName("updatedDate")]
    public string UpdatedDate { get; set; } = "";

    [JsonPropertyName("createdAt")]
    public string CreatedAt { get; set; } = "";

    [JsonPropertyName("updatedAt")]
    public string UpdatedAt { get; set; } = "";

    [JsonPropertyName("deletedAt")]
    public string? DeletedAt { get; set; }
}

public sealed class TrainingEmployeeBand
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("code")]
    public string Code { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("displayName")]
    public string? DisplayName { get; set; }

    [JsonPropertyName("description")]
    public string Description { get; set; } = "";

    [JsonPropertyName("bandLevel")]
    public int BandLevel { get; set; } = 1;

    [JsonPropertyName("bandType")]
    public string BandType { get; set; } = "grade";

    [JsonPropertyName("minExperienceYears")]
    public int MinExperienceYears { get; set; } = 0;

    [JsonPropertyName("maxExperienceYears")]
    public int? MaxExperienceYears { get; set; }

    [JsonPropertyName("salaryMin")]
    public decimal? SalaryMin { get; set; }

    [JsonPropertyName("salaryMax")]
    public decimal? SalaryMax { get; set; }

    [JsonPropertyName("currency")]
    public string Currency { get; set; } = "INR";

    [JsonPropertyName("parentBandId")]
    public string? ParentBandId { get; set; }

    [JsonPropertyName("sortOrder")]
    public int SortOrder { get; set; } = 0;

    [JsonPropertyName("isActive")]
    public bool IsActive { get; set; } = true;

    [JsonPropertyName("isExecutive")]
    public bool IsExecutive { get; set; } = false;

    [JsonPropertyName("settings")]
    public object? Settings { get; set; }

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";

    [JsonPropertyName("updatedId")]
    public string UpdatedId { get; set; } = "";

    [JsonPropertyName("updatedDate")]
    public string UpdatedDate { get; set; } = "";

    [JsonPropertyName("createdAt")]
    public string CreatedAt { get; set; } = "";

    [JsonPropertyName("updatedAt")]
    public string UpdatedAt { get; set; } = "";

    [JsonPropertyName("deletedAt")]
    public string? DeletedAt { get; set; }
}

public sealed class TrainingDesignation
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("bandId")]
    public string BandId { get; set; } = "";

    [JsonPropertyName("code")]
    public string Code { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("description")]
    public string Description { get; set; } = "";

    [JsonPropertyName("departmentId")]
    public string? DepartmentId { get; set; }

    [JsonPropertyName("jobFamily")]
    public string? JobFamily { get; set; }

    [JsonPropertyName("jobFunction")]
    public string? JobFunction { get; set; }

    [JsonPropertyName("isManagement")]
    public bool IsManagement { get; set; } = false;

    [JsonPropertyName("isLeadership")]
    public bool IsLeadership { get; set; } = false;

    [JsonPropertyName("reportsToDesignationId")]
    public string? ReportsToDesignationId { get; set; }

    [JsonPropertyName("sortOrder")]
    public int SortOrder { get; set; } = 0;

    [JsonPropertyName("isActive")]
    public bool IsActive { get; set; } = true;

    [JsonPropertyName("settings")]
    public object? Settings { get; set; }

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";

    [JsonPropertyName("updatedId")]
    public string UpdatedId { get; set; } = "";

    [JsonPropertyName("updatedDate")]
    public string UpdatedDate { get; set; } = "";

    [JsonPropertyName("createdAt")]
    public string CreatedAt { get; set; } = "";

    [JsonPropertyName("updatedAt")]
    public string UpdatedAt { get; set; } = "";

    [JsonPropertyName("deletedAt")]
    public string? DeletedAt { get; set; }
}