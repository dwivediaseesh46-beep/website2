using Microsoft.AspNetCore.Http;
using AspNetHttpMethods = Microsoft.AspNetCore.Http.HttpMethods;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Savior.BuildingBlocks.Authorization;
using Savior.BuildingBlocks.Errors;
using Savior.BuildingBlocks.Http;
using Savior.BuildingBlocks.Security;
using Savior.Modules.Roles.Services;

namespace Savior.Modules.Roles.Endpoints;

public static class RoleEndpoints
{
    private static readonly string[] AllMethods = ["GET", "POST", "PUT", "PATCH", "DELETE"];

    public static void Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapMethods("/api/v3/settings/roles", AllMethods, HandleCollectionAsync);
        endpoints.MapMethods("/api/v3/settings/roles/{id}", AllMethods, HandleByIdAsync);
    }

    private static async Task<IResult> HandleCollectionAsync(HttpContext ctx, RoleService roles, IJwtService jwt, ISessionUserResolver resolver)
    {
        switch (ctx.Request.Method)
        {
            case "GET":
            {
                await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var tenantId = ctx.GetTenantId();
                var list = await roles.ListAsync(tenantId, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, tenantId, roles = list, count = list.Count });
            }
            case "POST":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var request = await ctx.ReadJsonBodyAsync<CreateRoleRequest>(16 * 1024, ctx.RequestAborted);
                var role = await roles.CreateAsync(ctx, actor, request, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, role }, status: 201);
            }
            default:
                throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "GET or POST required");
        }
    }

    private static async Task<IResult> HandleByIdAsync(HttpContext ctx, string id, RoleService roles, IJwtService jwt, ISessionUserResolver resolver)
    {
        if (string.IsNullOrEmpty(id))
            throw AppException.NotFound("ROLE_NOT_FOUND", "role not found");

        switch (ctx.Request.Method)
        {
            case "PATCH":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                // Legacy order: existence was checked before the body was read.
                if (await roles.GetAsync(id, ctx.GetTenantId(), ctx.RequestAborted) is null)
                    throw AppException.NotFound("ROLE_NOT_FOUND", "role not found");
                var request = await ctx.ReadJsonBodyAsync<PatchRoleRequest>(null, ctx.RequestAborted);
                var role = await roles.PatchAsync(ctx, actor, id, request, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, role });
            }
            case "DELETE":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                await roles.DeleteAsync(ctx, actor, id, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new
                {
                    ok = true,
                    id,
                    softDeleted = true,
                    message = "Role soft deleted; record retained in database"
                });
            }
            default:
                throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "PATCH or DELETE required");
        }
    }
}
