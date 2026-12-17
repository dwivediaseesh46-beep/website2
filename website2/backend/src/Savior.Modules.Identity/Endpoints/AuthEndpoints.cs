using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Http;
using AspNetHttpMethods = Microsoft.AspNetCore.Http.HttpMethods;
using Microsoft.AspNetCore.Builder;
using Savior.BuildingBlocks.Common;
using Savior.BuildingBlocks.Errors;
using Savior.BuildingBlocks.Http;
using Savior.Modules.Identity.Services;

namespace Savior.Modules.Identity.Endpoints;

public sealed class LookupUserDto
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("username")] public string Username { get; set; } = "";
    [JsonPropertyName("email")] public string Email { get; set; } = "";
    [JsonPropertyName("fullName")] public string FullName { get; set; } = "";
    [JsonPropertyName("department")] public string Department { get; set; } = "";
    [JsonPropertyName("role")] public string Role { get; set; } = "";
    [JsonPropertyName("profileType")] public string ProfileType { get; set; } = "";
    [JsonPropertyName("createdAt")] public string CreatedAt { get; set; } = "";
}

public static class AuthEndpoints
{
    private static readonly string[] AllMethods = ["GET", "POST", "PUT", "PATCH", "DELETE"];

    public static void Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapMethods("/api/v3/auth/status", AllMethods, StatusAsync);
        endpoints.MapMethods("/api/v3/auth/login", AllMethods, LoginAsync);
        endpoints.MapMethods("/api/v3/auth/register", AllMethods, RegisterAsync);
        endpoints.MapMethods("/api/v3/auth/bootstrap-admin", AllMethods, BootstrapAdminAsync);
        endpoints.MapMethods("/api/v3/auth/me", AllMethods, MeAsync);
        endpoints.MapMethods("/api/v3/auth/logout", AllMethods, LogoutAsync);
        endpoints.MapMethods("/api/v3/users/lookup", AllMethods, LookupAsync);
    }

    private static async Task<IResult> StatusAsync(HttpContext ctx, AuthService auth)
    {
        if (ctx.Request.Method != AspNetHttpMethods.Get)
            throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "GET required");
        var (hasAdmin, envAdmin, userCount) = await auth.GetStatusAsync(ctx.RequestAborted);
        return FapiResult.Ok(ctx, new
        {
            ok = true,
            hasAdmin,
            envAdminConfigured = envAdmin,
            userCount
        });
    }

    private static async Task<IResult> LoginAsync(HttpContext ctx, AuthService auth)
    {
        if (ctx.Request.Method != AspNetHttpMethods.Post)
            throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "POST required");
        var request = await ctx.ReadJsonBodyAsync<LoginRequest>(64 * 1024, ctx.RequestAborted);
        var session = await auth.LoginAsync(request, ctx.ClientIpAddress(), ctx.RequestAborted);
        return TokenResult(ctx, session);
    }

    private static async Task<IResult> RegisterAsync(HttpContext ctx, AuthService auth)
    {
        if (ctx.Request.Method != AspNetHttpMethods.Post)
            throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "POST required");
        var request = await ctx.ReadJsonBodyAsync<RegisterRequest>(64 * 1024, ctx.RequestAborted);
        var session = await auth.RegisterAsync(request, ctx.ClientIpAddress(), ctx.RequestAborted);
        return TokenResult(ctx, session, status: 201);
    }

    private static async Task<IResult> BootstrapAdminAsync(HttpContext ctx, AuthService auth)
    {
        if (ctx.Request.Method != AspNetHttpMethods.Post)
            throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "POST required");
        var request = await ctx.ReadJsonBodyAsync<RegisterRequest>(null, ctx.RequestAborted);
        var session = await auth.BootstrapAdminAsync(request, ctx.RequestAborted);
        return TokenResult(ctx, session, status: 201);
    }

    private static async Task<IResult> MeAsync(HttpContext ctx, AuthService auth)
    {
        if (ctx.Request.Method != AspNetHttpMethods.Get)
            throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "GET required");
        var (user, claims) = await auth.GetMeAsync(ctx.GetBearerToken(), ctx.RequestAborted);
        ctx.Response.Headers["x-fapi-auth-date"] = TimeFmt.UnixToRfc3339(claims.Iat);
        return FapiResult.Ok(ctx, new { ok = true, user, claims });
    }

    private static async Task<IResult> LogoutAsync(HttpContext ctx, AuthService auth)
    {
        if (ctx.Request.Method != AspNetHttpMethods.Post)
            throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "POST required");
        await auth.LogoutAsync(ctx.GetBearerToken(), ctx.RequestAborted);
        return FapiResult.Ok(ctx, new { ok = true, revoked = true });
    }

    private static async Task<IResult> LookupAsync(HttpContext ctx, AuthService auth)
    {
        if (ctx.Request.Method != AspNetHttpMethods.Get)
            throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "GET required");
        var email = (ctx.Request.Query["email"].FirstOrDefault() ?? "").Trim().ToLowerInvariant();
        if (email.Length == 0)
            throw AppException.BadRequest("VALIDATION_ERROR", "email query parameter required");
        var user = await auth.LookupAsync(email, ctx.RequestAborted);
        if (user is null)
        {
            return FapiResult.Ok(ctx, new { ok = true, exists = false, user = (object?)null });
        }
        return FapiResult.Ok(ctx, new
        {
            ok = true,
            exists = true,
            user = new LookupUserDto
            {
                Id = user.Id, Username = user.Username, Email = user.Email, FullName = user.FullName,
                Department = user.Department, Role = user.Role, ProfileType = user.ProfileType, CreatedAt = user.CreatedAt
            }
        });
    }

    private static IResult TokenResult(HttpContext ctx, IssuedSession session, int status = 200) =>
        FapiResult.Ok(ctx, new
        {
            ok = true,
            token = session.Token,
            tokenType = "Bearer",
            expiresAt = TimeFmt.UnixToRfc3339(session.ExpiresAtUnix),
            user = session.User
        }, status);
}
