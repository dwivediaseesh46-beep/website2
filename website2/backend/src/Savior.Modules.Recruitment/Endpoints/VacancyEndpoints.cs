using Microsoft.AspNetCore.Http;
using AspNetHttpMethods = Microsoft.AspNetCore.Http.HttpMethods;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Savior.BuildingBlocks.Auditing;
using Savior.BuildingBlocks.Authorization;
using Savior.BuildingBlocks.Errors;
using Savior.BuildingBlocks.Http;
using Savior.BuildingBlocks.Security;
using Savior.Modules.Recruitment.Domain;
using Savior.Modules.Recruitment.Services;

namespace Savior.Modules.Recruitment.Endpoints;

public static class RecruitmentAuthHelpers
{
    public static async Task<ActorInfo?> TryAdminAsync(HttpContext ctx, IJwtService jwt, ISessionUserResolver resolver)
    {
        try { return await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted); }
        catch (AppException) { return null; }
    }

    public static async Task<ActorInfo?> TryAnyAsync(HttpContext ctx, IJwtService jwt, ISessionUserResolver resolver)
    {
        try { return await AnyAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted); }
        catch (AppException) { return null; }
    }
}

public sealed class JobStatusRequest
{
    public string Status { get; set; } = "";
}

public static class VacancyEndpoints
{
    private static readonly string[] AllMethods = ["GET", "POST", "PUT", "PATCH", "DELETE"];

    public static void Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapMethods("/api/v3/vacancies", AllMethods, HandleCollectionAsync);
        endpoints.MapMethods("/api/v3/vacancies/{id}", AllMethods, HandleByIdAsync);
        endpoints.MapMethods("/api/v3/vacancies/{id}/status", AllMethods, HandleStatusAsync);
    }

    private static async Task<IResult> HandleCollectionAsync(HttpContext ctx, RecruitmentService recruitment, IJwtService jwt, ISessionUserResolver resolver)
    {
        switch (ctx.Request.Method)
        {
            case "GET":
            {
                var tenantId = ctx.GetTenantId();
                var scope = ctx.Request.Query["scope"].FirstOrDefault() ?? "";
                var openOnly = true;
                if (string.Equals(scope, "all", StringComparison.OrdinalIgnoreCase) &&
                    await RecruitmentAuthHelpers.TryAdminAsync(ctx, jwt, resolver) is not null)
                {
                    openOnly = false;
                }
                var vacancies = await recruitment.ListVacanciesAsync(tenantId, openOnly, ctx.RequestAborted);
                return FapiResult.OkMirrored(ctx, new { ok = true, vacancies, count = vacancies.Count }, 200,
                    ("vacancies", vacancies));
            }
            case "POST":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var request = await ctx.ReadJsonBodyAsync<CreateJobPostRequest>(null, ctx.RequestAborted);
                var vacancy = await recruitment.CreateJobPostAsync(ctx, actor, request, ctx.RequestAborted);
                return FapiResult.OkMirrored(ctx, new { ok = true, vacancy }, 201, ("vacancy", vacancy));
            }
            default:
                throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "GET or POST required");
        }
    }

    private static async Task<IResult> HandleByIdAsync(HttpContext ctx, string id, RecruitmentService recruitment, IJwtService jwt, ISessionUserResolver resolver)
    {
        switch (ctx.Request.Method)
        {
            case "GET":
            {
                var tenantId = ctx.GetTenantId();
                var vacancy = await recruitment.GetVacancyAsync(id, tenantId, ctx.RequestAborted);
                if (vacancy is null)
                    throw AppException.NotFound("JOB_NOT_FOUND", "job post not found");
                if (vacancy.Status != JobPostStatus.Open &&
                    await RecruitmentAuthHelpers.TryAdminAsync(ctx, jwt, resolver) is null)
                    throw AppException.NotFound("JOB_NOT_FOUND", "job post not found");
                return FapiResult.OkMirrored(ctx, new { ok = true, vacancy }, 200, ("vacancy", vacancy));
            }
            case "PATCH":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var request = await ctx.ReadJsonBodyAsync<PatchJobPostRequest>(null, ctx.RequestAborted);
                var vacancy = await recruitment.PatchJobPostAsync(ctx, actor, id, request, ctx.RequestAborted);
                return FapiResult.OkMirrored(ctx, new { ok = true, vacancy }, 200, ("vacancy", vacancy));
            }
            case "DELETE":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                await recruitment.DeleteJobPostAsync(ctx, actor, id, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, id, softDeleted = true, message = "Job post deleted; record retained in database" });
            }
            default:
                throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "GET, PATCH or DELETE required");
        }
    }

    private static async Task<IResult> HandleStatusAsync(HttpContext ctx, string id, RecruitmentService recruitment, IJwtService jwt, ISessionUserResolver resolver)
    {
        if (ctx.Request.Method != AspNetHttpMethods.Patch)
            throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "PATCH required");
        var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
        var request = await ctx.ReadJsonBodyAsync<JobStatusRequest>(null, ctx.RequestAborted);
        var vacancy = await recruitment.SetJobStatusAsync(ctx, actor, id, request.Status ?? "", ctx.RequestAborted);
        return FapiResult.OkMirrored(ctx, new { ok = true, vacancy }, 200, ("vacancy", vacancy));
    }
}
