using Microsoft.AspNetCore.Http;
using AspNetHttpMethods = Microsoft.AspNetCore.Http.HttpMethods;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Savior.BuildingBlocks.Authorization;
using Savior.BuildingBlocks.Errors;
using Savior.BuildingBlocks.Http;
using Savior.BuildingBlocks.Security;
using Savior.Modules.Settings.Services;

namespace Savior.Modules.Settings.Endpoints;

public static class SettingsEndpoints
{
    private static readonly string[] AllMethods = ["GET", "POST", "PUT", "PATCH", "DELETE"];

    public static void Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapMethods("/api/v3/settings/smtp", AllMethods, HandleSmtpAsync);
        endpoints.MapMethods("/api/v3/settings", AllMethods, HandleGeneralAsync);
    }

    private static async Task<IResult> HandleSmtpAsync(HttpContext ctx, SettingsService settings, IJwtService jwt, ISessionUserResolver resolver)
    {
        switch (ctx.Request.Method)
        {
            case "GET":
            {
                await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var smtp = await settings.GetSmtpSettingsAsync(ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, smtp });
            }
            case "PUT":
            {
                await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var request = await ctx.ReadJsonBodyAsync<SmtpRequest>(null, ctx.RequestAborted);
                var saved = await settings.SaveSmtpSettingsAsync(request, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, smtp = saved });
            }
            default:
                throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "GET or PUT required");
        }
    }

    private static async Task<IResult> HandleGeneralAsync(HttpContext ctx, SettingsService settings, IJwtService jwt, ISessionUserResolver resolver)
    {
        if (ctx.Request.Method != AspNetHttpMethods.Get)
            throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "GET required");
        await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
        var map = await settings.GetGeneralSettingsAsync(ctx.RequestAborted);
        return FapiResult.Ok(ctx, new { ok = true, settings = map });
    }
}
