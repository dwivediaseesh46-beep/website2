using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Savior.BuildingBlocks.Errors;
using Savior.BuildingBlocks.Http;
using Savior.Modules.EmployeeZone.Data;

namespace Savior.Modules.EmployeeZone.Endpoints;

public static class EmployeeZoneEndpoints
{
    public static void Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapMethods("/api/v3/employee-zone", new[] { "GET", "POST" }, EmployeeZoneAsync);
        endpoints.MapMethods("/api/v3/employee-zone/{id}", new[] { "DELETE" }, DeleteEmployeeZoneAsync);
    }

    private static async Task<IResult> EmployeeZoneAsync(HttpContext ctx, EmployeeMediaRepository repo)
    {
        if (ctx.Request.Method == "GET")
        {
            var items = await repo.ListAsync(ctx.RequestAborted);
            return FapiResult.OkMirrored(ctx, new { ok = true, items }, 200, ("items", items));
        }

        if (ctx.Request.Method == "POST")
        {
            var body = await ctx.ReadJsonBodyAsync<EmployeeZonePostDto>(64 * 1024, ctx.RequestAborted);
            var created = await repo.CreateAsync(
                body.userId, body.uploaderName, body.title, body.department, body.mediaType,
                body.fileName, body.mimeType, body.fileSizeBytes, body.caption, body.mediaUrl,
                ctx.RequestAborted);
            return FapiResult.OkMirrored(ctx, new { ok = true, item = created }, 201, ("item", created));
        }

        throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "GET or POST required");
    }

    private static async Task<IResult> DeleteEmployeeZoneAsync(HttpContext ctx, string id, EmployeeMediaRepository repo)
    {
        await repo.DeleteAsync(id, ctx.RequestAborted);
        return Results.NoContent();
    }
}

public sealed class EmployeeZonePostDto
{
    [JsonPropertyName("userId")] public string userId { get; set; } = "";
    [JsonPropertyName("uploaderName")] public string uploaderName { get; set; } = "";
    [JsonPropertyName("title")] public string title { get; set; } = "";
    [JsonPropertyName("department")] public string department { get; set; } = "";
    [JsonPropertyName("mediaType")] public string mediaType { get; set; } = "";
    [JsonPropertyName("fileName")] public string fileName { get; set; } = "";
    [JsonPropertyName("mimeType")] public string mimeType { get; set; } = "";
    [JsonPropertyName("fileSizeBytes")] public long fileSizeBytes { get; set; }
    [JsonPropertyName("caption")] public string caption { get; set; } = "";
    [JsonPropertyName("mediaUrl")] public string mediaUrl { get; set; } = "";
}