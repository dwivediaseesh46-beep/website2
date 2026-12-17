using Microsoft.AspNetCore.Http;
using AspNetHttpMethods = Microsoft.AspNetCore.Http.HttpMethods;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Savior.BuildingBlocks.Authorization;
using Savior.BuildingBlocks.Errors;
using Savior.BuildingBlocks.Http;
using Savior.BuildingBlocks.Security;
using Savior.Modules.CustomFields.Services;

namespace Savior.Modules.CustomFields.Endpoints;

public static class CustomFieldEndpoints
{
    private static readonly string[] AllMethods = ["GET", "POST", "PUT", "PATCH", "DELETE"];

    public static void Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapMethods("/api/v3/settings/custom-fields", AllMethods, HandleCollectionAsync);
        endpoints.MapMethods("/api/v3/settings/custom-fields/{id}", AllMethods, HandleByIdAsync);
        endpoints.MapMethods("/api/v3/settings/custom-fields/values", AllMethods, HandleValuesAsync);
    }

    private static async Task<IResult> HandleCollectionAsync(HttpContext ctx, CustomFieldService fields, IJwtService jwt, ISessionUserResolver resolver)
    {
        switch (ctx.Request.Method)
        {
            case "GET":
            {
                await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var target = ctx.Request.Query["target"].ToString();
                var tenantId = ctx.GetTenantId();
                var list = string.IsNullOrEmpty(target)
                    ? await fields.ListAllDefsAsync(tenantId, ctx.RequestAborted)
                    : await fields.ListDefsAsync(target, tenantId, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, fields = list, count = list.Count, target });
            }
            case "POST":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var request = await ctx.ReadJsonBodyAsync<CreateCustomFieldRequest>(null, ctx.RequestAborted);
                var created = await fields.CreateAsync(ctx, actor, request, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, field = created }, status: 201);
            }
            default:
                throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "GET or POST required");
        }
    }

    private static async Task<IResult> HandleByIdAsync(HttpContext ctx, string id, CustomFieldService fields, IJwtService jwt, ISessionUserResolver resolver)
    {
        if (string.IsNullOrEmpty(id))
            throw AppException.NotFound("FIELD_NOT_FOUND", "custom field not found");

        switch (ctx.Request.Method)
        {
            case "PATCH":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var request = await ctx.ReadJsonBodyAsync<UpdateCustomFieldRequest>(null, ctx.RequestAborted);
                var updated = await fields.UpdateAsync(ctx, actor, id, request, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, field = updated });
            }
            case "DELETE":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                await fields.DeleteAsync(ctx, actor, id, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, id, softDeleted = true, message = "Custom field soft deleted; record retained in database" });
            }
            default:
                throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "PATCH or DELETE required");
        }
    }

    private static async Task<IResult> HandleValuesAsync(HttpContext ctx, CustomFieldService fields, IJwtService jwt, ISessionUserResolver resolver)
    {
        switch (ctx.Request.Method)
        {
            case "GET":
            {
                await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var entityType = ctx.Request.Query["entityType"].ToString();
                var entityId = ctx.Request.Query["entityId"].ToString();
                var tenantId = ctx.GetTenantId();
                if (string.IsNullOrEmpty(entityType) || string.IsNullOrEmpty(entityId))
                    throw AppException.BadRequest("VALIDATION_ERROR", "entityType and entityId query parameters required");
                var list = await fields.ListValuesAsync(entityType, entityId, tenantId, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, values = list, count = list.Count });
            }
            case "POST":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var request = await ctx.ReadJsonBodyAsync<UpsertCustomFieldValueRequest>(null, ctx.RequestAborted);
                await fields.UpsertValueAsync(ctx, actor, request, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true });
            }
            default:
                throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "GET or POST required");
        }
    }
}
