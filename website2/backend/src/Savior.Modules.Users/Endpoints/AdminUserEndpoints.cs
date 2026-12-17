using Microsoft.AspNetCore.Http;
using AspNetHttpMethods = Microsoft.AspNetCore.Http.HttpMethods;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Savior.BuildingBlocks.Authorization;
using Savior.BuildingBlocks.Errors;
using Savior.BuildingBlocks.Http;
using Savior.BuildingBlocks.Security;
using Savior.Modules.Users.Services;

namespace Savior.Modules.Users.Endpoints;

public static class AdminUserEndpoints
{
    private static readonly string[] AllMethods = ["GET", "POST", "PUT", "PATCH", "DELETE"];

    public static void Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapMethods("/api/v3/settings/users", AllMethods, HandleCollectionAsync);
        endpoints.MapMethods("/api/v3/settings/users/{id}", AllMethods, HandleByIdAsync);
    }

    private static async Task<IResult> HandleCollectionAsync(HttpContext ctx, AdminUserService users, IJwtService jwt, ISessionUserResolver resolver)
    {
        switch (ctx.Request.Method)
        {
            case "GET":
            {
                await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var tenantId = ctx.GetTenantId();
                var list = await users.ListAsync(tenantId, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, tenantId, users = list, count = list.Count });
            }
            case "POST":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var request = await ctx.ReadJsonBodyAsync<CreateUserRequest>(64 * 1024, ctx.RequestAborted);
                var user = await users.CreateAsync(ctx, actor, request, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, user }, status: 201);
            }
            default:
                throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "GET or POST required");
        }
    }

    private static async Task<IResult> HandleByIdAsync(HttpContext ctx, string id, AdminUserService users, IJwtService jwt, ISessionUserResolver resolver)
    {
        if (string.IsNullOrEmpty(id))
            throw AppException.NotFound("USER_NOT_FOUND", "user not found");

        switch (ctx.Request.Method)
        {
            case "PATCH":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var request = await ctx.ReadJsonBodyAsync<PatchUserRequest>(null, ctx.RequestAborted);
                var user = await users.PatchAsync(ctx, actor, id, request, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, user });
            }
            case "DELETE":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                await users.DeleteAsync(ctx, actor, id, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new
                {
                    ok = true,
                    id,
                    softDeleted = true,
                    message = "User soft deleted; record retained in database"
                });
            }
            default:
                throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "PATCH or DELETE required");
        }
    }
}
