using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Savior.BuildingBlocks.Auditing;
using Savior.BuildingBlocks.Common;
using Savior.BuildingBlocks.Errors;
using Savior.BuildingBlocks.Security;
using Savior.BuildingBlocks.Tenancy;

namespace Savior.BuildingBlocks.Http;

public static class HttpContextExtensions
{
    public const string InteractionIdKey = "fapiInteractionId";
    public const string ActorKey = "currentActor";

    public static string InteractionId(this HttpContext ctx)
    {
        if (ctx.Items.TryGetValue(InteractionIdKey, out var value) && value is string s && s.Length > 0)
            return s;
        var generated = ScryptKdf.RandomHex(16);
        ctx.Items[InteractionIdKey] = generated;
        return generated;
    }

    public static void SetInteractionId(this HttpContext ctx, string interactionId) =>
        ctx.Items[InteractionIdKey] = interactionId;

    public static string ClientIpAddress(this HttpContext ctx)
    {
        var forwarded = ctx.Request.Headers["X-Forwarded-For"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(forwarded))
            return forwarded.Split(',')[0].Trim();
        var realIp = ctx.Request.Headers["X-Real-IP"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(realIp)) return realIp.Trim();
        return ctx.Connection.RemoteIpAddress?.ToString() ?? "";
    }

    public static ActorInfo? GetActor(this HttpContext ctx) =>
        ctx.Items.TryGetValue(ActorKey, out var value) ? value as ActorInfo : null;

    public static void SetActor(this HttpContext ctx, ActorInfo actor) => ctx.Items[ActorKey] = actor;

    public static string GetTenantId(this HttpContext ctx)
    {
        var actor = ctx.GetActor();
        if (actor is not null && !string.IsNullOrWhiteSpace(actor.TenantId))
            return actor.TenantId.Trim();
        var header = ctx.Request.Headers["X-Tenant-Id"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(header)) return header.Trim();
        return TenantContext.DefaultTenantId;
    }

    public static string GetBearerToken(this HttpContext ctx)
    {
        var auth = ctx.Request.Headers.Authorization.FirstOrDefault() ?? "";
        return auth.StartsWith("Bearer ", StringComparison.Ordinal) ? auth["Bearer ".Length..] : "";
    }

    public static async Task AuditFromRequestAsync(
        this HttpContext ctx, IAuditWriter writer, AuditEntry entry, CancellationToken cancellationToken = default)
    {
        entry.Ip ??= ctx.ClientIpAddress();
        entry.Browser ??= ctx.Request.Headers.UserAgent.FirstOrDefault() ?? "";
        entry.Host ??= ctx.Request.Host.Value ?? "";
        entry.TenantId ??= ctx.GetTenantId();
        var actor = ctx.GetActor();
        if (actor is not null)
        {
            entry.ActorId ??= actor.Id;
            entry.ActorRole ??= actor.Role;
        }
        await writer.WriteAsync(entry, cancellationToken);
    }

    public static Task LogDocumentActivityAsync(
        this HttpContext ctx, IAuditWriter writer, string action, string documentName, string entity, string entityId, int sizeBytes,
        CancellationToken cancellationToken = default) =>
        ctx.AuditFromRequestAsync(writer, new AuditEntry
        {
            Action = action,
            Entity = entity,
            EntityId = entityId,
            Metadata = new Dictionary<string, object?>
            {
                ["documentName"] = documentName,
                ["sizeBytes"] = sizeBytes,
                ["source"] = "ui"
            }
        }, cancellationToken);

    public static async Task<T> ReadJsonBodyAsync<T>(this HttpContext ctx, int? maxBytes, CancellationToken cancellationToken = default)
        where T : class
    {
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        try
        {
            if (maxBytes is not null)
            {
                var contentLength = ctx.Request.ContentLength;
                if (contentLength is not null && contentLength.Value > maxBytes.Value)
                    throw AppException.PayloadTooLarge("PAYLOAD_TOO_LARGE", "request body too large");

                using var memory = new MemoryStream();
                var buffer = new byte[8192];
                int read;
                while ((read = await ctx.Request.Body.ReadAsync(buffer, cancellationToken)) > 0)
                {
                    memory.Write(buffer, 0, read);
                    if (memory.Length > maxBytes.Value)
                        throw AppException.PayloadTooLarge("PAYLOAD_TOO_LARGE", "request body too large");
                }
                if (memory.Length == 0)
                    throw AppException.BadRequest("VALIDATION_ERROR", "invalid JSON");
                memory.Position = 0;
                var result = await JsonSerializer.DeserializeAsync<T>(memory, options, cancellationToken);
                return result ?? throw AppException.BadRequest("VALIDATION_ERROR", "invalid JSON");
            }

            var value = await JsonSerializer.DeserializeAsync<T>(ctx.Request.Body, options, cancellationToken);
            return value ?? throw AppException.BadRequest("VALIDATION_ERROR", "invalid JSON");
        }
        catch (AppException) { throw; }
        catch (JsonException) { throw AppException.BadRequest("VALIDATION_ERROR", "invalid JSON"); }
        catch (IOException) { throw AppException.BadRequest("VALIDATION_ERROR", "invalid request body"); }
    }
}

public static class FapiResult
{
    public static IResult Ok(HttpContext ctx, object data, int status = 200)
    {
        SetFapiHeaders(ctx);
        return Results.Json(new FapiEnvelope
        {
            Ok = status is >= 200 and < 300,
            Data = data,
            Meta = NewMeta(ctx)
        }, statusCode: status);
    }

    public static IResult OkMirrored(HttpContext ctx, object data, int status, params (string Key, object? Value)[] mirrors)
    {
        SetFapiHeaders(ctx);
        var extra = new Dictionary<string, object?>();
        foreach (var (key, value) in mirrors)
            extra[key] = value;
        return Results.Json(new FapiEnvelope
        {
            Ok = status is >= 200 and < 300,
            Data = data,
            Extra = extra,
            Meta = NewMeta(ctx)
        }, statusCode: status);
    }

    public static FapiEnvelope ErrorEnvelope(HttpContext ctx, AppException error) => new()
    {
        Ok = false,
        Error = new FapiErrorBody { Status = error.StatusCode, Code = error.Code, Error = error.Message },
        Meta = NewMeta(ctx)
    };

    public static void SetFapiHeaders(HttpContext ctx)
    {
        ctx.Response.Headers["x-fapi-api-version"] = FapiConstants.ApiVersion;
        ctx.Response.Headers["x-fapi-interaction-id"] = ctx.InteractionId();
        ctx.Response.Headers["x-content-type-options"] = "nosniff";
        ctx.Response.Headers["cache-control"] = "no-store";
    }

    private static FapiMeta NewMeta(HttpContext ctx) => new()
    {
        ApiVersion = FapiConstants.ApiVersion,
        InteractionId = ctx.InteractionId(),
        Service = FapiConstants.ServiceName,
        Timestamp = TimeFmt.NowRfc3339()
    };
}
