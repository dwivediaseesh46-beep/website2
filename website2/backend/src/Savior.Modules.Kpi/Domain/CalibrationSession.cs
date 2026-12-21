using System.Text.Json.Serialization;

namespace Savior.Modules.Kpi.Domain;

public sealed class CalibrationSession
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("cycle_id")]
    public string CycleId { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("description")]
    public string Description { get; set; } = "";

    [JsonPropertyName("facilitator_id")]
    public string FacilitatorId { get; set; } = "";

    [JsonPropertyName("participants")]
    public string ParticipantsJson { get; set; } = "[]";

    [JsonPropertyName("status")]
    public string Status { get; set; } = "";

    [JsonPropertyName("scheduled_at")]
    public string? ScheduledAt { get; set; }

    [JsonPropertyName("completed_at")]
    public string? CompletedAt { get; set; }

    [JsonPropertyName("tenant_id")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("created_id")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("created_date")]
    public string CreatedDate { get; set; } = "";
}