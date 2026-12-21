using System.Text.Json.Serialization;

namespace Savior.Modules.Kpi.Domain;

public sealed class AppraisalGoal
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("appraisal_id")]
    public string AppraisalId { get; set; } = "";

    [JsonPropertyName("title")]
    public string Title { get; set; } = "";

    [JsonPropertyName("description")]
    public string Description { get; set; } = "";

    [JsonPropertyName("goal_type")]
    public string GoalType { get; set; } = "";

    [JsonPropertyName("target_date")]
    public string? TargetDate { get; set; }

    [JsonPropertyName("status")]
    public string Status { get; set; } = "";

    [JsonPropertyName("progress")]
    public decimal Progress { get; set; }

    [JsonPropertyName("tenant_id")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("created_id")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("created_date")]
    public string CreatedDate { get; set; } = "";
}