using System.Text.Json.Serialization;

namespace Savior.BuildingBlocks.Http;

public static class FapiConstants
{
    public const string ApiVersion = "3.0.0";
    public const string ServiceName = "savior-auth-dotnet";
    public const string Issuer = "savior-stj-fapi-3.0";
    public const string Audience = "savior-enterprise-api";
}

public sealed class FapiEnvelope
{
    [JsonPropertyName("ok")]
    public bool Ok { get; set; }

    [JsonPropertyName("data")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public object? Data { get; set; }

    [JsonPropertyName("error")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public FapiErrorBody? Error { get; set; }

    [JsonPropertyName("meta")]
    public FapiMeta Meta { get; set; } = new();

    [JsonExtensionData]
    public Dictionary<string, object?>? Extra { get; set; }
}

public sealed class FapiErrorBody
{
    [JsonPropertyName("status")]
    public int Status { get; set; }

    [JsonPropertyName("code")]
    public string Code { get; set; } = "";

    [JsonPropertyName("error")]
    public string Error { get; set; } = "";
}

public sealed class FapiMeta
{
    [JsonPropertyName("apiVersion")]
    public string ApiVersion { get; set; } = FapiConstants.ApiVersion;

    [JsonPropertyName("interactionId")]
    public string InteractionId { get; set; } = "";

    [JsonPropertyName("service")]
    public string Service { get; set; } = FapiConstants.ServiceName;

    [JsonPropertyName("timestamp")]
    public string Timestamp { get; set; } = "";
}
