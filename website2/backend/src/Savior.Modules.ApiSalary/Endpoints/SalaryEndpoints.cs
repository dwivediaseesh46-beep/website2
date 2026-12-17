using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Savior.BuildingBlocks.Authorization;
using Savior.BuildingBlocks.Http;
using Savior.BuildingBlocks.Security;
using Savior.Modules.ApiSalary.Services;

namespace Savior.Modules.ApiSalary.Endpoints;

public static class SalaryEndpoints
{
    private static readonly string[] AllMethods = ["GET", "POST", "PUT", "PATCH", "DELETE"];

    public static void Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapMethods("/api/v3/salary/structures", AllMethods, HandleStructuresAsync);
        endpoints.MapMethods("/api/v3/salary/structures/{id}", AllMethods, HandleStructureByIdAsync);
        endpoints.MapMethods("/api/v3/salary/components", AllMethods, HandleComponentsAsync);
        endpoints.MapMethods("/api/v3/salary/components/{id}", AllMethods, HandleComponentByIdAsync);
        endpoints.MapMethods("/api/v3/salary/payroll", AllMethods, HandlePayrollAsync);
    }

    private static async Task<IResult> HandleStructuresAsync(HttpContext ctx, SalaryService salary, IJwtService jwt, ISessionUserResolver resolver)
    {
        switch (ctx.Request.Method)
        {
            case "GET":
            {
                await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var tenantId = ctx.GetTenantId();
                var includeInactive = ctx.Request.Query["includeInactive"].ToString() == "true";
                var list = await salary.ListStructuresAsync(tenantId, includeInactive, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, structures = list, count = list.Count });
            }
            case "POST":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var request = await ctx.ReadJsonBodyAsync<CreateSalaryStructureRequest>(null, ctx.RequestAborted);
                var created = await salary.CreateStructureAsync(ctx, actor, request, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, structure = created }, status: 201);
            }
            default:
                throw new NotImplementedException();
        }
    }

    private static async Task<IResult> HandleStructureByIdAsync(HttpContext ctx, string id, SalaryService salary, IJwtService jwt, ISessionUserResolver resolver)
    {
        if (string.IsNullOrEmpty(id))
            throw new NotImplementedException();

        switch (ctx.Request.Method)
        {
            case "PATCH":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var request = await ctx.ReadJsonBodyAsync<UpdateSalaryStructureRequest>(null, ctx.RequestAborted);
                var updated = await salary.UpdateStructureAsync(ctx, actor, id, request, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, structure = updated });
            }
            case "DELETE":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                await salary.DeleteStructureAsync(ctx, actor, id, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, id, softDeleted = true });
            }
            default:
                throw new NotImplementedException();
        }
    }

    private static async Task<IResult> HandleComponentsAsync(HttpContext ctx, SalaryService salary, IJwtService jwt, ISessionUserResolver resolver)
    {
        switch (ctx.Request.Method)
        {
            case "GET":
            {
                await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var structureId = ctx.Request.Query["structureId"].ToString();
                var tenantId = ctx.GetTenantId();
                if (string.IsNullOrEmpty(structureId))
                    throw new NotImplementedException();
                var list = await salary.ListComponentsAsync(structureId, tenantId, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, components = list, count = list.Count });
            }
            case "POST":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var request = await ctx.ReadJsonBodyAsync<CreateSalaryComponentRequest>(null, ctx.RequestAborted);
                var created = await salary.CreateComponentAsync(ctx, actor, request, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, component = created }, status: 201);
            }
            default:
                throw new NotImplementedException();
        }
    }

    private static async Task<IResult> HandleComponentByIdAsync(HttpContext ctx, string id, SalaryService salary, IJwtService jwt, ISessionUserResolver resolver)
    {
        if (string.IsNullOrEmpty(id))
            throw new NotImplementedException();

        switch (ctx.Request.Method)
        {
            case "PATCH":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var request = await ctx.ReadJsonBodyAsync<UpdateSalaryComponentRequest>(null, ctx.RequestAborted);
                var updated = await salary.UpdateComponentAsync(ctx, actor, id, request, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, component = updated });
            }
            case "DELETE":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                await salary.DeleteComponentAsync(ctx, actor, id, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, id });
            }
            default:
                throw new NotImplementedException();
        }
    }

    private static async Task<IResult> HandlePayrollAsync(HttpContext ctx, SalaryService salary, IJwtService jwt, ISessionUserResolver resolver)
    {
        switch (ctx.Request.Method)
        {
            case "GET":
            {
                await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var tenantId = ctx.GetTenantId();
                var list = await salary.ListPayrollRunsAsync(tenantId, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, payrollRuns = list, count = list.Count });
            }
            case "POST":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var request = await ctx.ReadJsonBodyAsync<CreatePayrollRunRequest>(null, ctx.RequestAborted);
                var created = await salary.CreatePayrollRunAsync(ctx, actor, request, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, payrollRun = created }, status: 201);
            }
            default:
                throw new NotImplementedException();
        }
    }
}
