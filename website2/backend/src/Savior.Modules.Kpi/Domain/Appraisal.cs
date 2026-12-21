using System.Text.Json.Serialization;

namespace Savior.Modules.Kpi.Domain;

public sealed class Appraisal
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("cycle_id")]
    public string CycleId { get; set; } = "";

    [JsonPropertyName("employee_id")]
    public string EmployeeId { get; set; } = "";

    [JsonPropertyName("manager_id")]
    public string? ManagerId { get; set; }

    [JsonPropertyName("template_id")]
    public string? TemplateId { get; set; }

    [JsonPropertyName("status")]
    public string Status { get; set; } = "";

    [JsonPropertyName("self_score")]
    public decimal? SelfScore { get; set; }

    [JsonPropertyName("manager_score")]
    public decimal? ManagerScore { get; set; }

    [JsonPropertyName("peer_score")]
    public decimal? PeerScore { get; set; }

    [JsonPropertyName("final_score")]
    public decimal? FinalScore { get; set; }

    [JsonPropertyName("overall_rating")]
    public string? OverallRating { get; set; }

    [JsonPropertyName("strengths")]
    public string Strengths { get; set; } = "";

    [JsonPropertyName("improvement_areas")]
    public string ImprovementAreas { get; set; } = "";

    [JsonPropertyName("goals")]
    public string Goals { get; set; } = "";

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