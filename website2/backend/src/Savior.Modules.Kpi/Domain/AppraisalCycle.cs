using System.Text.Json.Serialization;

namespace Savior.Modules.Kpi.Domain;

public sealed class AppraisalCycle
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("code")]
    public string Code { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("description")]
    public string Description { get; set; } = "";

    [JsonPropertyName("cycle_type")]
    public string CycleType { get; set; } = "";

    [JsonPropertyName("start_date")]
    public string StartDate { get; set; } = "";

    [JsonPropertyName("end_date")]
    public string EndDate { get; set; } = "";

    [JsonPropertyName("self_assessment_start")]
    public string? SelfAssessmentStart { get; set; }

    [JsonPropertyName("self_assessment_end")]
    public string? SelfAssessmentEnd { get; set; }

    [JsonPropertyName("manager_review_start")]
    public string? ManagerReviewStart { get; set; }

    [JsonPropertyName("manager_review_end")]
    public string? ManagerReviewEnd { get; set; }

    [JsonPropertyName("peer_review_start")]
    public string? PeerReviewStart { get; set; }

    [JsonPropertyName("peer_review_end")]
    public string? PeerReviewEnd { get; set; }

    [JsonPropertyName("calibration_start")]
    public string? CalibrationStart { get; set; }

    [JsonPropertyName("calibration_end")]
    public string? CalibrationEnd { get; set; }

    [JsonPropertyName("status")]
    public string Status { get; set; } = "";

    [JsonPropertyName("is_active")]
    public bool IsActive { get; set; } = true;

    [JsonPropertyName("tenant_id")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("created_id")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("updated_id")]
    public string UpdatedId { get; set; } = "";

    [JsonPropertyName("created_date")]
    public string CreatedDate { get; set; } = "";

    [JsonPropertyName("updated_date")]
    public string UpdatedDate { get; set; } = "";

    [JsonPropertyName("created_at")]
    public string CreatedAt { get; set; } = "";

    [JsonPropertyName("updated_at")]
    public string UpdatedAt { get; set; } = "";

    [JsonPropertyName("deleted_at")]
    public string? DeletedAt { get; set; }
}