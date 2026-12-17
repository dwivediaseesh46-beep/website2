using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Savior.BuildingBlocks.Errors;
using Savior.BuildingBlocks.Http;

namespace Savior.Api.Middleware;

public sealed class ExceptionEnvelopeMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionEnvelopeMiddleware> _logger;

    public ExceptionEnvelopeMiddleware(RequestDelegate next, ILogger<ExceptionEnvelopeMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext ctx)
    {
        try
        {
            await _next(ctx);
        }
        catch (AppException ex)
        {
            await WriteErrorAsync(ctx, ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "PANIC RECOVERED {InteractionId} {Method} {Path}",
                ctx.InteractionId(), ctx.Request.Method, ctx.Request.Path);
            await WriteErrorAsync(ctx,
                AppException.Internal("INTERNAL_SERVER_ERROR", "An unexpected server error occurred"));
        }
    }

    private static async Task WriteErrorAsync(HttpContext ctx, AppException error)
    {
        if (ctx.Response.HasStarted) return;
        FapiResult.SetFapiHeaders(ctx);
        ctx.Response.StatusCode = error.StatusCode;
        ctx.Response.ContentType = "application/json";
        var envelope = FapiResult.ErrorEnvelope(ctx, error);
        await ctx.Response.WriteAsync(JsonSerializer.Serialize(envelope));
    }
}

public sealed class SecurityHeadersMiddleware
{
    private readonly RequestDelegate _next;

    public SecurityHeadersMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext ctx)
    {
        if (ctx.Request.IsHttps)
            ctx.Response.Headers["Strict-Transport-Security"] = "max-age=31536000; includeSubDomains; preload";
        ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
        ctx.Response.Headers["X-Frame-Options"] = "DENY";
        ctx.Response.Headers["X-XSS-Protection"] = "1; mode=block";
        ctx.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        ctx.Response.Headers["Permissions-Policy"] = "geolocation=(), microphone=(), camera=()";
        ctx.Response.Headers["Content-Security-Policy"] =
            "default-src 'self'; script-src 'self' 'unsafe-inline'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; connect-src 'self' http://localhost:3000 http://localhost:8080; frame-ancestors 'none';";
        await _next(ctx);
    }
}
