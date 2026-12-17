using Microsoft.AspNetCore.Http;
using AspNetHttpMethods = Microsoft.AspNetCore.Http.HttpMethods;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Savior.BuildingBlocks.Authorization;
using Savior.BuildingBlocks.Errors;
using Savior.BuildingBlocks.Http;
using Savior.BuildingBlocks.Security;
using Savior.Modules.Leadership.Services;

namespace Savior.Modules.Leadership.Endpoints;

public static class LeadershipEndpoints
{
    private static readonly string[] AllMethods = ["GET", "POST", "PUT", "PATCH", "DELETE"];

    public static void Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapMethods("/api/v3/settings/leadership", AllMethods,
            (HttpContext ctx, LeadershipService svc, IJwtService jwt, ISessionUserResolver resolver) => HandleAsync(ctx, null, svc, jwt, resolver));
        endpoints.MapMethods("/api/v3/settings/leadership/{id}", AllMethods,
            (HttpContext ctx, string id, LeadershipService svc, IJwtService jwt, ISessionUserResolver resolver) => HandleAsync(ctx, id, svc, jwt, resolver));
    }

    private static async Task<IResult> HandleAsync(
        HttpContext ctx, string? id, LeadershipService leadership, IJwtService jwt, ISessionUserResolver resolver)
    {
        switch (ctx.Request.Method)
        {
            case "GET":
            {
                // Public read (refactor): the marketing pages fetch this without a token.
                // Legacy Go required admin here, so those pages always fell back to static data.
                var members = await leadership.ListAsync(ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, leadership = members });
            }
            case "POST":
            {
                await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var request = await ctx.ReadJsonBodyAsync<LeadershipRequest>(null, ctx.RequestAborted);
                var member = await leadership.CreateAsync(ctx, request, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, leadership = member }, status: 201);
            }
            case "PATCH":
            {
                await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                if (string.IsNullOrEmpty(id) || id == "/")
                    throw AppException.NotFound("NOT_FOUND", "leadership member not found");
                var request = await ctx.ReadJsonBodyAsync<LeadershipRequest>(null, ctx.RequestAborted);
                var member = await leadership.UpdateAsync(ctx, id, request, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, leadership = member });
            }
            case "DELETE":
            {
                await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                if (string.IsNullOrEmpty(id) || id == "/")
                    throw AppException.NotFound("NOT_FOUND", "leadership member not found");
                await leadership.DeleteAsync(id, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, id });
            }
            default:
                throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "GET, POST, PATCH, or DELETE required");
        }
    }
}
