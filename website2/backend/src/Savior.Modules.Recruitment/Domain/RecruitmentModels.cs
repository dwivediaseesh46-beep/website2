using System.Text.Json.Serialization;

namespace Savior.Modules.Recruitment.Domain;

public static class JobPostStatus
{
    public const string Draft = "draft";
    public const string Open = "open";
    public const string OnHold = "on_hold";
    public const string Closed = "closed";

    public static bool IsValid(string s) => s is Draft or Open or OnHold or Closed;
}

public static class ApplicationStage
{
    public const string Applied = "applied";
    public const string Screening = "screening";
    public const string Interview = "interview";
    public const string Assessment = "assessment";
    public const string Offer = "offer";
    public const string Hired = "hired";
    public const string Rejected = "rejected";
    public const string Withdrawn = "withdrawn";

    public static bool IsValid(string s) =>
        s is Applied or Screening or Interview or Assessment or Offer or Hired or Rejected or Withdrawn;
}

public sealed class JobPost
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("code")] public string Code { get; set; } = "";
    [JsonPropertyName("title")] public string Title { get; set; } = "";
    [JsonPropertyName("department")] public string Department { get; set; } = "";
    [JsonPropertyName("locations")] public string Locations { get; set; } = "";
    [JsonPropertyName("employmentType")] public string EmploymentType { get; set; } = "";
    [JsonPropertyName("experience")] public string Experience { get; set; } = "";
    [JsonPropertyName("description")] public string Description { get; set; } = "";
    [JsonPropertyName("responsibilities")] public string Responsibilities { get; set; } = "";
    [JsonPropertyName("requiredSkills")] public List<string> RequiredSkills { get; set; } = new();
    [JsonPropertyName("niceToHaveSkills")] public List<string> NiceToHaveSkills { get; set; } = new();
    [JsonPropertyName("qualifications")] public string Qualifications { get; set; } = "";
    [JsonPropertyName("openings")] public int Openings { get; set; } = 1;
    [JsonPropertyName("salaryMin")] public decimal? SalaryMin { get; set; }
    [JsonPropertyName("salaryMax")] public decimal? SalaryMax { get; set; }
    [JsonPropertyName("currency")] public string Currency { get; set; } = "INR";
    [JsonPropertyName("status")] public string Status { get; set; } = JobPostStatus.Open;
    [JsonPropertyName("applicationDeadline")] public string? ApplicationDeadline { get; set; }
    [JsonPropertyName("publishedAt")] public string? PublishedAt { get; set; }
    [JsonPropertyName("closedAt")] public string? ClosedAt { get; set; }
    [JsonPropertyName("postedBy")] public string PostedBy { get; set; } = "";
    [JsonPropertyName("userId")] public string? UserId { get; set; }
    [JsonPropertyName("tenantId")] public string TenantId { get; set; } = "";
    [JsonPropertyName("createdAt")] public string CreatedAt { get; set; } = "";
    [JsonPropertyName("updatedAt")] public string UpdatedAt { get; set; } = "";
    [JsonPropertyName("customFields")] public Dictionary<string, string> CustomFields { get; set; } = new();
}

public sealed class RecruitmentApplication
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("applicationNo")] public string ApplicationNo { get; set; } = "";
    [JsonPropertyName("jobPostId")] public string JobPostId { get; set; } = "";
    [JsonPropertyName("vacancyId")] public string VacancyId { get; set; } = "";
    [JsonPropertyName("roleTitle")] public string RoleTitle { get; set; } = "";
    [JsonPropertyName("fullName")] public string FullName { get; set; } = "";
    [JsonPropertyName("email")] public string Email { get; set; } = "";
    [JsonPropertyName("phone")] public string Phone { get; set; } = "";
    [JsonPropertyName("preferredCity")] public string PreferredCity { get; set; } = "";
    [JsonPropertyName("currentCompany")] public string CurrentCompany { get; set; } = "";
    [JsonPropertyName("currentRole")] public string CurrentRole { get; set; } = "";
    [JsonPropertyName("totalExperienceYears")] public decimal? TotalExperienceYears { get; set; }
    [JsonPropertyName("noticePeriodDays")] public int? NoticePeriodDays { get; set; }
    [JsonPropertyName("currentCtc")] public string CurrentCtc { get; set; } = "";
    [JsonPropertyName("expectedCtc")] public string ExpectedCtc { get; set; } = "";
    [JsonPropertyName("linkedinUrl")] public string LinkedinUrl { get; set; } = "";
    [JsonPropertyName("summary")] public string Summary { get; set; } = "";
    [JsonPropertyName("coverNote")] public string CoverNote { get; set; } = "";
    [JsonPropertyName("resumeFileName")] public string ResumeFileName { get; set; } = "";
    [JsonPropertyName("resumeMimeType")] public string ResumeMimeType { get; set; } = "";
    [JsonPropertyName("source")] public string Source { get; set; } = "careers";
    [JsonPropertyName("stage")] public string Stage { get; set; } = ApplicationStage.Applied;
    [JsonPropertyName("status")] public string Status { get; set; } = ApplicationStage.Applied;
    [JsonPropertyName("candidateUsername")] public string CandidateUsername { get; set; } = "";
    [JsonPropertyName("confirmedBy")] public string ConfirmedBy { get; set; } = "";
    [JsonPropertyName("confirmedAt")] public string? ConfirmedAt { get; set; }
    [JsonPropertyName("hrNotes")] public string HrNotes { get; set; } = "";
    [JsonPropertyName("createdAt")] public string CreatedAt { get; set; } = "";
    [JsonPropertyName("updatedAt")] public string UpdatedAt { get; set; } = "";
    [JsonPropertyName("customFields")] public Dictionary<string, string> CustomFields { get; set; } = new();
    [JsonIgnore] public string ResumeDataUrl { get; set; } = "";
    [JsonIgnore] public string TenantId { get; set; } = "";
}

public sealed class RecruitmentInterview
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("applicationId")] public string ApplicationId { get; set; } = "";
    [JsonPropertyName("jobPostId")] public string? JobPostId { get; set; }
    [JsonPropertyName("round")] public string Round { get; set; } = "hr";
    [JsonPropertyName("interviewDate")] public string InterviewDate { get; set; } = "";
    [JsonPropertyName("interviewTime")] public string InterviewTime { get; set; } = "";
    [JsonPropertyName("scheduledAt")] public string ScheduledAt { get; set; } = "";
    [JsonPropertyName("durationMinutes")] public int DurationMinutes { get; set; } = 60;
    [JsonPropertyName("interviewMode")] public string InterviewMode { get; set; } = "";
    [JsonPropertyName("venue")] public string Venue { get; set; } = "";
    [JsonPropertyName("interviewers")] public List<string> Interviewers { get; set; } = new();
    [JsonPropertyName("panelNotes")] public string PanelNotes { get; set; } = "";
    [JsonPropertyName("notes")] public string Notes { get; set; } = "";
    [JsonPropertyName("status")] public string Status { get; set; } = "scheduled";
    [JsonPropertyName("outcome")] public string Outcome { get; set; } = "pending";
    [JsonPropertyName("feedback")] public string Feedback { get; set; } = "";
    [JsonPropertyName("createdAt")] public string CreatedAt { get; set; } = "";
    [JsonIgnore] public string TenantId { get; set; } = "";
}

public sealed class RecruitmentOffer
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("applicationId")] public string ApplicationId { get; set; } = "";
    [JsonPropertyName("jobPostId")] public string? JobPostId { get; set; }
    [JsonPropertyName("candidateName")] public string CandidateName { get; set; } = "";
    [JsonPropertyName("candidateEmail")] public string CandidateEmail { get; set; } = "";
    [JsonPropertyName("positionTitle")] public string PositionTitle { get; set; } = "";
    [JsonPropertyName("roleTitle")] public string RoleTitle { get; set; } = "";
    [JsonPropertyName("department")] public string Department { get; set; } = "";
    [JsonPropertyName("location")] public string Location { get; set; } = "";
    [JsonPropertyName("joiningDate")] public string? JoiningDate { get; set; }
    [JsonPropertyName("offerValidUntil")] public string? OfferValidUntil { get; set; }
    [JsonPropertyName("ctcAnnual")] public string CtcAnnual { get; set; } = "";
    [JsonPropertyName("monthlyCtc")] public string MonthlyCtc { get; set; } = "";
    [JsonPropertyName("terms")] public string Terms { get; set; } = "";
    [JsonPropertyName("hrName")] public string HrName { get; set; } = "";
    [JsonPropertyName("status")] public string Status { get; set; } = "draft";
    [JsonPropertyName("sentAt")] public string? SentAt { get; set; }
    [JsonPropertyName("respondedAt")] public string? RespondedAt { get; set; }
    [JsonPropertyName("candidatePhone")] public string CandidatePhone { get; set; } = "";
    [JsonPropertyName("idType")] public string IdType { get; set; } = "";
    [JsonPropertyName("idNumber")] public string IdNumber { get; set; } = "";
    [JsonPropertyName("noticePeriod")] public string NoticePeriod { get; set; } = "";
    [JsonPropertyName("signature")] public string Signature { get; set; } = "";
    [JsonPropertyName("acceptedTerms")] public bool? AcceptedTerms { get; set; }
    [JsonPropertyName("startDateConfirmed")] public bool? StartDateConfirmed { get; set; }
    [JsonPropertyName("notes")] public string Notes { get; set; } = "";
    [JsonPropertyName("createdAt")] public string CreatedAt { get; set; } = "";
    [JsonPropertyName("updatedAt")] public string UpdatedAt { get; set; } = "";
    [JsonPropertyName("customFields")] public Dictionary<string, string> CustomFields { get; set; } = new();
    [JsonIgnore] public string ResumeDataUrl { get; set; } = "";
    [JsonIgnore] public string TenantId { get; set; } = "";
}

public sealed class RecruitmentDocument
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("applicationId")] public string ApplicationId { get; set; } = "";
    [JsonPropertyName("docCategory")] public string DocCategory { get; set; } = "other";
    [JsonPropertyName("title")] public string Title { get; set; } = "";
    [JsonPropertyName("fileName")] public string FileName { get; set; } = "";
    [JsonPropertyName("mimeType")] public string MimeType { get; set; } = "";
    [JsonPropertyName("fileSizeBytes")] public long FileSizeBytes { get; set; }
    [JsonPropertyName("fileDataUrl")] public string FileDataUrl { get; set; } = "";
    [JsonPropertyName("notes")] public string Notes { get; set; } = "";
    [JsonPropertyName("uploadedBy")] public string? UploadedBy { get; set; }
    [JsonPropertyName("uploadedByType")] public string UploadedByType { get; set; } = "candidate";
    [JsonPropertyName("createdAt")] public string CreatedAt { get; set; } = "";
    [JsonIgnore] public string TenantId { get; set; } = "";
}
