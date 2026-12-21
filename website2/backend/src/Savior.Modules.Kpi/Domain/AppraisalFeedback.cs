using System.Text.Json.Serialization;

namespace Savior.Modules.Kpi.Domain;

public sealed class AppraisalFeedback
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("appraisal_id")]
    public string AppraisalId { get; set; } = "";

    [JsonPropertyName("reviewer_id")]
    public string ReviewerId { get; set; } = "";

    [JsonPropertyName("reviewer_type")]
    public string ReviewerType { get; set; } = "";

    [JsonPropertyName("relationship")]
    public string Relationship { get; set; } = "";

    [JsonPropertyName("competency_id")]
    public string? CompetencyId { get; set; }

    [JsonPropertyName("rating")]
    public decimal? Rating { get; set; }

    [JsonPropertyName("comments")]
    public string Comments { get; set; } = "";

    [JsonPropertyName("strengths")]
    public string Strengths { get; set; } = "";

    [JsonPropertyName("improvement_areas")]
    public string ImprovementAreas { get; set; } = "";

    [JsonPropertyName("status")]
    public string Status { get; set; } = "";

    [JsonPropertyName("submitted_at")]
    public string? SubmittedAt { get; set; }

    [JsonPropertyName("tenant_id")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("created_id")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("created_date")]
    public string CreatedDate { get; set; } = "";
}