using System.Text.Json.Serialization;

namespace Savior.Modules.Kpi.Domain;

public sealed class CompetencyLevel
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("competency_id")]
    public string CompetencyId { get; set; } = "";

    [JsonPropertyName("level")]
    public int Level { get; set; }

    [JsonPropertyName("label")]
    public string Label { get; set; } = "";

    [JsonPropertyName("description")]
    public string Description { get; set; } = "";

    [JsonPropertyName("behavioral_indicators")]
    public string BehavioralIndicators { get; set; } = "";

    [JsonPropertyName("score_min")]
    public decimal ScoreMin { get; set; }

    [JsonPropertyName("score_max")]
    public decimal ScoreMax { get; set; }

    [JsonPropertyName("tenant_id")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("created_id")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("created_date")]
    public string CreatedDate { get; set; } = "";
}