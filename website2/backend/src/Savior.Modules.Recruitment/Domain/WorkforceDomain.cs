using System.Text.Json.Serialization;

namespace Savior.Modules.Recruitment.Domain;

// ---------------------------------------------------------------------------
// Position & Headcount Management
// ---------------------------------------------------------------------------

public static class PositionStatus
{
    public const string Active = "active";
    public const string Frozen = "frozen";
    public const string Closed = "closed";
    public static bool IsValid(string s) => s is Active or Frozen or Closed;
}

public static class RequisitionStatus
{
    public const string Draft = "draft";
    public const string Submitted = "submitted";
    public const string PendingApproval = "pending_approval";
    public const string Approved = "approved";
    public const string Rejected = "rejected";
    public const string OnHold = "on_hold";
    public const string Closed = "closed";
    public const string Cancelled = "cancelled";
    public static bool IsValid(string s) =>
        s is Draft or Submitted or PendingApproval or Approved or Rejected or OnHold or Closed or Cancelled;
}

public static class RequisitionType
{
    public const string Backfill = "backfill";
    public const string NetNew = "net_new";
    public static bool IsValid(string s) => s is Backfill or NetNew;
}

public sealed class Position
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("code")] public string Code { get; set; } = "";
    [JsonPropertyName("title")] public string Title { get; set; } = "";
    [JsonPropertyName("department")] public string Department { get; set; } = "";
    [JsonPropertyName("location")] public string Location { get; set; } = "";
    [JsonPropertyName("jobGrade")] public string JobGrade { get; set; } = "";
    [JsonPropertyName("jobBand")] public string JobBand { get; set; } = "";
    [JsonPropertyName("employmentType")] public string EmploymentType { get; set; } = "full-time";
    [JsonPropertyName("headcountApproved")] public int HeadcountApproved { get; set; } = 1;
    [JsonPropertyName("headcountFilled")] public int HeadcountFilled { get; set; } = 0;
    [JsonPropertyName("costCenter")] public string CostCenter { get; set; } = "";
    [JsonPropertyName("budgetCode")] public string BudgetCode { get; set; } = "";
    [JsonPropertyName("salaryMin")] public decimal? SalaryMin { get; set; }
    [JsonPropertyName("salaryMax")] public decimal? SalaryMax { get; set; }
    [JsonPropertyName("currency")] public string Currency { get; set; } = "INR";
    [JsonPropertyName("isBackfill")] public bool IsBackfill { get; set; }
    [JsonPropertyName("replacedPositionId")] public string? ReplacedPositionId { get; set; }
    [JsonPropertyName("reportsToPositionId")] public string? ReportsToPositionId { get; set; }
    [JsonPropertyName("status")] public string Status { get; set; } = PositionStatus.Active;
    [JsonPropertyName("tenantId")] public string TenantId { get; set; } = "";
    [JsonPropertyName("createdAt")] public string CreatedAt { get; set; } = "";
    [JsonPropertyName("updatedAt")] public string UpdatedAt { get; set; } = "";
}

public sealed class PositionRequisition
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("requisitionNo")] public string RequisitionNo { get; set; } = "";
    [JsonPropertyName("positionId")] public string? PositionId { get; set; }
    [JsonPropertyName("positionCode")] public string? PositionCode { get; set; }
    [JsonPropertyName("title")] public string Title { get; set; } = "";
    [JsonPropertyName("department")] public string Department { get; set; } = "";
    [JsonPropertyName("location")] public string Location { get; set; } = "";
    [JsonPropertyName("jobGrade")] public string JobGrade { get; set; } = "";
    [JsonPropertyName("jobBand")] public string JobBand { get; set; } = "";
    [JsonPropertyName("employmentType")] public string EmploymentType { get; set; } = "full-time";
    [JsonPropertyName("headcountRequested")] public int HeadcountRequested { get; set; } = 1;
    [JsonPropertyName("requisitionType")] public string RequisitionType { get; set; } = "backfill";
    [JsonPropertyName("costCenter")] public string CostCenter { get; set; } = "";
    [JsonPropertyName("budgetCode")] public string BudgetCode { get; set; } = "";
    [JsonPropertyName("salaryMin")] public decimal? SalaryMin { get; set; }
    [JsonPropertyName("salaryMax")] public decimal? SalaryMax { get; set; }
    [JsonPropertyName("currency")] public string Currency { get; set; } = "INR";
    [JsonPropertyName("justification")] public string Justification { get; set; } = "";
    [JsonPropertyName("jdTemplateId")] public string? JdTemplateId { get; set; }
    [JsonPropertyName("jdSnapshot")] public string JdSnapshot { get; set; } = "";
    [JsonPropertyName("status")] public string Status { get; set; } = RequisitionStatus.Draft;
    [JsonPropertyName("submittedBy")] public string SubmittedBy { get; set; } = "";
    [JsonPropertyName("submittedByName")] public string SubmittedByName { get; set; } = "";
    [JsonPropertyName("submittedAt")] public string? SubmittedAt { get; set; }
    [JsonPropertyName("approvedBy")] public string ApprovedBy { get; set; } = "";
    [JsonPropertyName("approvedAt")] public string? ApprovedAt { get; set; }
    [JsonPropertyName("tenantId")] public string TenantId { get; set; } = "";
    [JsonPropertyName("createdAt")] public string CreatedAt { get; set; } = "";
    [JsonPropertyName("updatedAt")] public string UpdatedAt { get; set; } = "";
}
// ---------------------------------------------------------------------------
// Job Description (JD) Library
// ---------------------------------------------------------------------------

public sealed class JdTemplate
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("code")] public string Code { get; set; } = "";
    [JsonPropertyName("title")] public string Title { get; set; } = "";
    [JsonPropertyName("department")] public string Department { get; set; } = "";
    [JsonPropertyName("jobGrade")] public string JobGrade { get; set; } = "";
    [JsonPropertyName("jobBand")] public string JobBand { get; set; } = "";
    [JsonPropertyName("employmentType")] public string EmploymentType { get; set; } = "full-time";
    [JsonPropertyName("experience")] public string Experience { get; set; } = "";
    [JsonPropertyName("qualifications")] public string Qualifications { get; set; } = "";
    [JsonPropertyName("description")] public string Description { get; set; } = "";
    [JsonPropertyName("responsibilities")] public string Responsibilities { get; set; } = "";
    [JsonPropertyName("requiredSkills")] public List<string> RequiredSkills { get; set; } = new();
    [JsonPropertyName("niceToHaveSkills")] public List<string> NiceToHaveSkills { get; set; } = new();
    [JsonPropertyName("competencies")] public List<string> Competencies { get; set; } = new();
    [JsonPropertyName("salaryMin")] public decimal? SalaryMin { get; set; }
    [JsonPropertyName("salaryMax")] public decimal? SalaryMax { get; set; }
    [JsonPropertyName("currency")] public string Currency { get; set; } = "INR";
    [JsonPropertyName("isApproved")] public bool IsApproved { get; set; }
    [JsonPropertyName("approvedBy")] public string ApprovedBy { get; set; } = "";
    [JsonPropertyName("approvedAt")] public string? ApprovedAt { get; set; }
    [JsonPropertyName("version")] public int Version { get; set; } = 1;
    [JsonPropertyName("isActive")] public bool IsActive { get; set; } = true;
    [JsonPropertyName("tenantId")] public string TenantId { get; set; } = "";
    [JsonPropertyName("createdAt")] public string CreatedAt { get; set; } = "";
    [JsonPropertyName("updatedAt")] public string UpdatedAt { get; set; } = "";
}
// ---------------------------------------------------------------------------
// Dynamic Approval Workflows
// ---------------------------------------------------------------------------

public static class ApprovalInstanceStatus
{
    public const string Pending = "pending";
    public const string Approved = "approved";
    public const string Rejected = "rejected";
    public const string OnHold = "on_hold";
    public const string Escalated = "escalated";
    public static bool IsValid(string s) => s is Pending or Approved or Rejected or OnHold or Escalated;
}

public static class ApprovalStepStatus
{
    public const string Pending = "pending";
    public const string Approved = "approved";
    public const string Rejected = "rejected";
    public const string Skipped = "skipped";
    public const string Escalated = "escalated";
    public static bool IsValid(string s) => s is Pending or Approved or Rejected or Skipped or Escalated;
}

public static class ApprovalRuleOperator
{
    public const string Gt = "gt";
    public const string Gte = "gte";
    public const string Lt = "lt";
    public const string Lte = "lte";
    public const string Eq = "eq";
    public const string Neq = "neq";
    public const string In = "in";
    public const string NotIn = "not_in";
    public static bool IsValid(string s) =>
        s is Gt or Gte or Lt or Lte or Eq or Neq or In or NotIn;
}

public sealed class ApprovalWorkflow
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("code")] public string Code { get; set; } = "";
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("description")] public string Description { get; set; } = "";
    [JsonPropertyName("entityType")] public string EntityType { get; set; } = "requisition";
    [JsonPropertyName("isActive")] public bool IsActive { get; set; } = true;
    [JsonPropertyName("tenantId")] public string TenantId { get; set; } = "";
    [JsonPropertyName("createdAt")] public string CreatedAt { get; set; } = "";
    [JsonPropertyName("updatedAt")] public string UpdatedAt { get; set; } = "";
}

public sealed class ApprovalRule
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("workflowId")] public string WorkflowId { get; set; } = "";
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("conditionField")] public string ConditionField { get; set; } = "";
    [JsonPropertyName("conditionOperator")] public string ConditionOperator { get; set; } = "";
    [JsonPropertyName("conditionValue")] public string ConditionValue { get; set; } = "";
    [JsonPropertyName("actionRouteTo")] public string ActionRouteTo { get; set; } = "";
    [JsonPropertyName("actionLevel")] public int ActionLevel { get; set; } = 1;
    [JsonPropertyName("isActive")] public bool IsActive { get; set; } = true;
    [JsonPropertyName("tenantId")] public string TenantId { get; set; } = "";
    [JsonPropertyName("createdAt")] public string CreatedAt { get; set; } = "";
    [JsonPropertyName("updatedAt")] public string UpdatedAt { get; set; } = "";
}

public sealed class ApprovalInstance
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("instanceNo")] public string InstanceNo { get; set; } = "";
    [JsonPropertyName("requisitionId")] public string RequisitionId { get; set; } = "";
    [JsonPropertyName("workflowId")] public string? WorkflowId { get; set; }
    [JsonPropertyName("status")] public string Status { get; set; } = ApprovalInstanceStatus.Pending;
    [JsonPropertyName("currentLevel")] public int CurrentLevel { get; set; } = 1;
    [JsonPropertyName("currentApprover")] public string CurrentApprover { get; set; } = "";
    [JsonPropertyName("currentApproverName")] public string CurrentApproverName { get; set; } = "";
    [JsonPropertyName("decidedBy")] public string DecidedBy { get; set; } = "";
    [JsonPropertyName("decidedByName")] public string DecidedByName { get; set; } = "";
    [JsonPropertyName("decidedAt")] public string? DecidedAt { get; set; }
    [JsonPropertyName("decisionComment")] public string DecisionComment { get; set; } = "";
    [JsonPropertyName("steps")] public List<ApprovalStep> Steps { get; set; } = new();
    [JsonPropertyName("tenantId")] public string TenantId { get; set; } = "";
    [JsonPropertyName("createdAt")] public string CreatedAt { get; set; } = "";
    [JsonPropertyName("updatedAt")] public string UpdatedAt { get; set; } = "";
}

public sealed class ApprovalStep
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("instanceId")] public string InstanceId { get; set; } = "";
    [JsonPropertyName("levelNo")] public int LevelNo { get; set; } = 1;
    [JsonPropertyName("approverRole")] public string ApproverRole { get; set; } = "";
    [JsonPropertyName("approverUser")] public string? ApproverUser { get; set; }
    [JsonPropertyName("approverUserName")] public string ApproverUserName { get; set; } = "";
    [JsonPropertyName("status")] public string Status { get; set; } = ApprovalStepStatus.Pending;
    [JsonPropertyName("actionTakenAt")] public string? ActionTakenAt { get; set; }
    [JsonPropertyName("actionComment")] public string ActionComment { get; set; } = "";
    [JsonPropertyName("slaDueAt")] public string? SlaDueAt { get; set; }
    [JsonPropertyName("escalatedTo")] public string EscalatedTo { get; set; } = "";
    [JsonPropertyName("escalatedAt")] public string? EscalatedAt { get; set; }
    [JsonPropertyName("tenantId")] public string TenantId { get; set; } = "";
    [JsonPropertyName("createdAt")] public string CreatedAt { get; set; } = "";
    [JsonPropertyName("updatedAt")] public string UpdatedAt { get; set; } = "";
}
// ---------------------------------------------------------------------------
// SLA & Escalation Rules
// ---------------------------------------------------------------------------

public sealed class SlaPolicy
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("code")] public string Code { get; set; } = "";
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("entityType")] public string EntityType { get; set; } = "requisition";
    [JsonPropertyName("slaHours")] public int SlaHours { get; set; } = 24;
    [JsonPropertyName("warningThresholdHours")] public int WarningThresholdHours { get; set; } = 4;
    [JsonPropertyName("escalateAfterHours")] public int EscalateAfterHours { get; set; } = 48;
    [JsonPropertyName("escalateToRole")] public string EscalateToRole { get; set; } = "";
    [JsonPropertyName("isActive")] public bool IsActive { get; set; } = true;
    [JsonPropertyName("tenantId")] public string TenantId { get; set; } = "";
    [JsonPropertyName("createdAt")] public string CreatedAt { get; set; } = "";
    [JsonPropertyName("updatedAt")] public string UpdatedAt { get; set; } = "";
}