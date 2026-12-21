using Microsoft.AspNetCore.Http;
using AspNetHttpMethods = Microsoft.AspNetCore.Http.HttpMethods;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Builder;
using Savior.BuildingBlocks.Authorization;
using Savior.BuildingBlocks.Errors;
using Savior.BuildingBlocks.Http;
using Savior.BuildingBlocks.Security;
using Savior.Modules.Visitors.Data;
using Savior.Modules.Visitors.Domain;
using Savior.Modules.Visitors.Services;

namespace Savior.Modules.Visitors.Endpoints;

public static class VisitorPassEndpoints
{
    private static readonly string[] AllMethods = ["GET", "POST", "PUT", "PATCH", "DELETE"];

    public static void Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapMethods("/api/v3/visitors/requests", AllMethods, HandleRequestsAsync);
        endpoints.MapMethods("/api/v3/visitors/passes/{id}/confirm", AllMethods, HandleConfirmAsync);
        endpoints.MapMethods("/api/v3/visitors/passes/{id}/approve", AllMethods, HandleApproveAsync);
        endpoints.MapMethods("/api/v3/visitors/passes/{id}/reject", AllMethods, HandleRejectAsync);
        endpoints.MapMethods("/api/v3/visitors/passes/{id}", AllMethods, HandlePassByIdAsync);
        endpoints.MapMethods("/api/v3/visitors/my-pass", AllMethods, HandleMyPassAsync);
    }

    private static async Task<IResult> HandleRequestsAsync(HttpContext ctx, VisitorPassService service, IJwtService jwt, ISessionUserResolver resolver)
    {
        switch (ctx.Request.Method)
        {
            case "GET":
            {
                var actor = await AnyAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var tenantId = ctx.GetTenantId();
                var list = await service.ListAsync(tenantId, ctx.RequestAborted);
                return FapiResult.OkMirrored(ctx, new { ok = true, passes = list, count = list.Count }, 200, ("passes", list));
            }
            case "POST":
            {
                var actor = await AnyAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var request = await ctx.ReadJsonBodyAsync<VisitorPassRequest>(64 * 1024, ctx.RequestAborted);
                var created = await service.CreateAsync(ctx, actor.Id, request, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, pass = created }, status: 201);
            }
            default:
                throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "GET or POST required");
        }
    }

    private static async Task<IResult> HandleConfirmAsync(HttpContext ctx, string id, VisitorPassService service, IJwtService jwt, ISessionUserResolver resolver)
    {
        if (string.IsNullOrEmpty(id))
            throw new NotImplementedException();

        switch (ctx.Request.Method)
        {
            case "POST":
            {
                var actor = await AnyAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var request = await ctx.ReadJsonBodyAsync<VisitorPassRequest>(64 * 1024, ctx.RequestAborted);
                var updated = await service.ConfirmAsync(ctx, actor.Id, id, request, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, pass = updated }, status: 200);
            }
            default:
                throw new NotImplementedException();
        }
    }

    private static async Task<IResult> HandleApproveAsync(HttpContext ctx, string id, VisitorPassService service, IJwtService jwt, ISessionUserResolver resolver)
    {
        switch (ctx.Request.Method)
        {
            case "POST":
            {
                var actor = await AnyAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var updated = await service.ApproveAsync(ctx, actor.Id, id, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, pass = updated }, status: 200);
            }
            default:
                throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "POST required");
        }
    }

    private static async Task<IResult> HandleRejectAsync(HttpContext ctx, string id, VisitorPassService service, IJwtService jwt, ISessionUserResolver resolver)
    {
        switch (ctx.Request.Method)
        {
            case "POST":
            {
                var actor = await AnyAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                await service.RejectAsync(ctx, actor.Id, id, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, id }, status: 200);
            }
            default:
                throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "POST required");
        }
    }

    private static async Task<IResult> HandlePassByIdAsync(HttpContext ctx, string id, VisitorPassService service, IJwtService jwt, ISessionUserResolver resolver)
    {
        switch (ctx.Request.Method)
        {
            case "GET":
            {
                var actor = await AnyAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var pass = await service.GetAsync(id, ctx.GetTenantId(), ctx.RequestAborted)
                    ?? throw AppException.NotFound("PASS_NOT_FOUND", "visitor pass not found");
                return FapiResult.Ok(ctx, new { ok = true, pass });
            }
            case "PATCH":
            {
                var actor = await AnyAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var pass = await service.GetAsync(id, ctx.GetTenantId(), ctx.RequestAborted)
                    ?? throw AppException.NotFound("PASS_NOT_FOUND", "visitor pass not found");
                var request = await ctx.ReadJsonBodyAsync<VisitorPassRequest>(64 * 1024, ctx.RequestAborted);
                var updated = await service.UpdateAsync(pass.Id, request, actor.Id, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, pass = updated });
            }
            case "DELETE":
            {
                var actor = await AnyAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var tenantId = ctx.GetTenantId();
                var pass = await service.GetAsync(id, tenantId, ctx.RequestAborted)
                    ?? throw AppException.NotFound("PASS_NOT_FOUND", "visitor pass not found");
                await service.SoftDeleteAsync(ctx, actor.Id, id, tenantId, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, pass, softDeleted = true });
            }
            default:
                throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "GET, PATCH or DELETE required");
        }
    }

    private static async Task<IResult> HandleMyPassAsync(HttpContext ctx, VisitorPassService service, IJwtService jwt, ISessionUserResolver resolver)
    {
        if (ctx.Request.Method != AspNetHttpMethods.Get)
            throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "GET required");

        var actor = await AnyAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
        var tenantId = ctx.GetTenantId();
        var passes = await service.ListAsync(tenantId, ctx.RequestAborted);
        var userPasses = passes.Where(p => string.Equals(p.VisitorUsername, actor.Username, StringComparison.OrdinalIgnoreCase) || string.Equals(p.Email, actor.Email, StringComparison.OrdinalIgnoreCase)).ToList();
        return FapiResult.Ok(ctx, new { ok = true, passes = userPasses, count = userPasses.Count });
    }
}
