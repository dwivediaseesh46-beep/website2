using Microsoft.AspNetCore.Http;
using AspNetHttpMethods = Microsoft.AspNetCore.Http.HttpMethods;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Savior.BuildingBlocks.Authorization;
using Savior.BuildingBlocks.Http;
using Savior.BuildingBlocks.Security;
using Savior.Modules.Kpi.Services;

namespace Savior.Modules.Kpi.Endpoints;

public static class KpiEndpoints
{
    private static readonly string[] AllMethods = ["GET", "POST", "PUT", "PATCH", "DELETE"];

    public static void Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapMethods("/api/v3/kpi/metrics", AllMethods, HandleMetricsAsync);
        endpoints.MapMethods("/api/v3/kpi/metrics/{id}", AllMethods, HandleMetricByIdAsync);
        endpoints.MapMethods("/api/v3/kpi/targets", AllMethods, HandleTargetsAsync);
        endpoints.MapMethods("/api/v3/kpi/targets/{id}", AllMethods, HandleTargetByIdAsync);
        endpoints.MapMethods("/api/v3/kpi/results", AllMethods, HandleResultsAsync);
    }

    private static async Task<IResult> HandleMetricsAsync(HttpContext ctx, KpiService kpi, IJwtService jwt, ISessionUserResolver resolver)
    {
        switch (ctx.Request.Method)
        {
            case "GET":
            {
                await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var tenantId = ctx.GetTenantId();
                var includeInactive = ctx.Request.Query["includeInactive"].ToString() == "true";
                var list = await kpi.ListMetricsAsync(tenantId, includeInactive, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, metrics = list, count = list.Count });
            }
            case "POST":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var request = await ctx.ReadJsonBodyAsync<CreateKpiMetricRequest>(null, ctx.RequestAborted);
                var created = await kpi.CreateMetricAsync(ctx, actor, request, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, metric = created }, status: 201);
            }
            default:
                throw new NotImplementedException();
        }
    }

    private static async Task<IResult> HandleMetricByIdAsync(HttpContext ctx, string id, KpiService kpi, IJwtService jwt, ISessionUserResolver resolver)
    {
        if (string.IsNullOrEmpty(id))
            throw new NotImplementedException();

        switch (ctx.Request.Method)
        {
            case "PATCH":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var request = await ctx.ReadJsonBodyAsync<UpdateKpiMetricRequest>(null, ctx.RequestAborted);
                var updated = await kpi.UpdateMetricAsync(ctx, actor, id, request, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, metric = updated });
            }
            case "DELETE":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                await kpi.DeleteMetricAsync(ctx, actor, id, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, id, softDeleted = true });
            }
            default:
                throw new NotImplementedException();
        }
    }

    private static async Task<IResult> HandleTargetsAsync(HttpContext ctx, KpiService kpi, IJwtService jwt, ISessionUserResolver resolver)
    {
        switch (ctx.Request.Method)
        {
            case "GET":
            {
                await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var metricId = ctx.Request.Query["metricId"].ToString();
                var tenantId = ctx.GetTenantId();
                if (string.IsNullOrEmpty(metricId))
                    throw new NotImplementedException();
                var list = await kpi.ListTargetsAsync(metricId, tenantId, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, targets = list, count = list.Count });
            }
            case "POST":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var request = await ctx.ReadJsonBodyAsync<CreateKpiTargetRequest>(null, ctx.RequestAborted);
                var created = await kpi.CreateTargetAsync(ctx, actor, request, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, target = created }, status: 201);
            }
            default:
                throw new NotImplementedException();
        }
    }

    private static async Task<IResult> HandleTargetByIdAsync(HttpContext ctx, string id, KpiService kpi, IJwtService jwt, ISessionUserResolver resolver)
    {
        if (string.IsNullOrEmpty(id))
            throw new NotImplementedException();

        switch (ctx.Request.Method)
        {
            case "PATCH":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var request = await ctx.ReadJsonBodyAsync<UpdateKpiTargetRequest>(null, ctx.RequestAborted);
                var updated = await kpi.UpdateTargetAsync(ctx, actor, id, request, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, target = updated });
            }
            case "DELETE":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                await kpi.DeleteTargetAsync(ctx, actor, id, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, id });
            }
            default:
                throw new NotImplementedException();
        }
    }

    private static async Task<IResult> HandleResultsAsync(HttpContext ctx, KpiService kpi, IJwtService jwt, ISessionUserResolver resolver)
    {
        switch (ctx.Request.Method)
        {
            case "GET":
            {
                await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var tenantId = ctx.GetTenantId();
                var metricId = ctx.Request.Query["metricId"].ToString();
                var period = ctx.Request.Query["period"].ToString();
                var list = await kpi.ListResultsAsync(tenantId,
                    string.IsNullOrEmpty(metricId) ? null : metricId,
                    string.IsNullOrEmpty(period) ? null : period,
                    ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, results = list, count = list.Count });
            }
            case "POST":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var request = await ctx.ReadJsonBodyAsync<CreateKpiResultRequest>(null, ctx.RequestAborted);
                var created = await kpi.CreateResultAsync(ctx, actor, request, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, result = created }, status: 201);
            }
            default:
                throw new NotImplementedException();
        }
    }
}
