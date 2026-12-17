using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using AspNetHttpMethods = Microsoft.AspNetCore.Http.HttpMethods;
using Savior.BuildingBlocks.Http;
using Savior.BuildingBlocks.Security;

namespace Savior.Api.Middleware;

public sealed class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext ctx)
    {
        var interactionId = ctx.Request.Headers["x-fapi-interaction-id"].FirstOrDefault();
        if (string.IsNullOrEmpty(interactionId)) interactionId = ScryptKdf.RandomHex(16);
        ctx.SetInteractionId(interactionId);
        ctx.Response.Headers["x-fapi-interaction-id"] = interactionId;

        var stopwatch = Stopwatch.StartNew();
        try
        {
            await _next(ctx);
        }
        finally
        {
            stopwatch.Stop();
            _logger.LogInformation(
                "REQUEST {InteractionId} {Method} {Path} {Status} {DurationMs}ms {RemoteAddr}",
                interactionId,
                ctx.Request.Method,
                ctx.Request.Path,
                ctx.Response.StatusCode,
                stopwatch.ElapsedMilliseconds,
                ctx.Connection.RemoteIpAddress);
        }
    }
}

public sealed class CorsMiddleware
{
    private static readonly string[] AllowedOrigins =
    [
        "http://localhost:3000",
        "http://localhost:5173",
        "http://127.0.0.1:3000",
        "http://127.0.0.1:5173"
    ];

    private readonly RequestDelegate _next;

    public CorsMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext ctx)
    {
        var origin = ctx.Request.Headers.Origin.FirstOrDefault() ?? "";
        var allowOrigin = "*";
        foreach (var allowed in AllowedOrigins)
        {
            if (allowed == origin)
            {
                allowOrigin = origin;
                break;
            }
        }

        ctx.Response.Headers["Access-Control-Allow-Origin"] = allowOrigin;
        ctx.Response.Headers["Access-Control-Allow-Credentials"] = "true";
        ctx.Response.Headers["Access-Control-Allow-Methods"] = "GET, POST, PUT, PATCH, DELETE, OPTIONS";
        ctx.Response.Headers["Access-Control-Allow-Headers"] =
            "Content-Type, Authorization, x-fapi-interaction-id, x-fapi-api-version";

        if (AspNetHttpMethods.IsOptions(ctx.Request.Method))
        {
            ctx.Response.StatusCode = StatusCodes.Status204NoContent;
            return;
        }
        await _next(ctx);
    }
}
