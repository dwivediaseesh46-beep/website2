using Microsoft.AspNetCore.Http;
using AspNetHttpMethods = Microsoft.AspNetCore.Http.HttpMethods;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Savior.BuildingBlocks.Authorization;
using Savior.BuildingBlocks.Errors;
using Savior.BuildingBlocks.Http;
using Savior.BuildingBlocks.Security;
using Savior.Modules.Recruitment.Domain;
using Savior.Modules.Recruitment.Services;

namespace Savior.Modules.Recruitment.Endpoints;

public sealed class InterviewPassRequest
{
    public string? ApplicationId { get; set; }
}

public static class RecruitmentEndpoints
{
    private static readonly string[] AllMethods = ["GET", "POST", "PUT", "PATCH", "DELETE"];

    public static void Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapMethods("/api/v3/recruitment/apply", AllMethods, ApplyAsync);
        endpoints.MapMethods("/api/v3/recruitment/applications", AllMethods, ListApplicationsAsync);
        endpoints.MapMethods("/api/v3/recruitment/applications/{id}", AllMethods, ApplicationByIdAsync);
        endpoints.MapMethods("/api/v3/recruitment/applications/{id}/confirm-interview", AllMethods, ConfirmInterviewAsync);
        endpoints.MapMethods("/api/v3/recruitment/calendar", AllMethods, CalendarAsync);
        endpoints.MapMethods("/api/v3/recruitment/interviews", AllMethods, ListInterviewsAsync);
        endpoints.MapMethods("/api/v3/recruitment/interviews/call", AllMethods, CallInterviewAsync);
        endpoints.MapMethods("/api/v3/recruitment/my-portal", AllMethods, MyPortalAsync);
        endpoints.MapMethods("/api/v3/recruitment/my-offer", AllMethods, MyOfferAsync);
        endpoints.MapMethods("/api/v3/recruitment/offer/confirm", AllMethods, ConfirmOfferAsync);
        endpoints.MapMethods("/api/v3/recruitment/offers", AllMethods, OffersAsync);
        endpoints.MapMethods("/api/v3/recruitment/documents", AllMethods, CreateDocumentAsync);
        endpoints.MapMethods("/api/v3/recruitment/candidate-documents", AllMethods, CandidateDocumentsAsync);
        endpoints.MapMethods("/api/v3/recruitment/documents/by-application/{id}", AllMethods, DocumentsByApplicationAsync);
        endpoints.MapMethods("/api/v3/recruitment/documents/{id}", AllMethods, DocumentByIdAsync);
        endpoints.MapMethods("/api/v3/recruitment/interview-pass", AllMethods, InterviewPassAsync);
        endpoints.MapMethods("/api/v3/recruitment/resignation", AllMethods, ResignationAsync);
    }

    private static async Task<IResult> ApplyAsync(HttpContext ctx, RecruitmentService recruitment)
    {
        if (ctx.Request.Method != AspNetHttpMethods.Post)
            throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "POST required");
        var request = await ctx.ReadJsonBodyAsync<ApplyRequest>(null, ctx.RequestAborted);
        var application = await recruitment.ApplyAsync(ctx, request, ctx.RequestAborted);
        return FapiResult.OkMirrored(ctx, new { ok = true, id = application.Id, application }, 201,
            ("id", application.Id), ("application", application));
    }

    private static async Task<IResult> ListApplicationsAsync(HttpContext ctx, RecruitmentService recruitment, IJwtService jwt, ISessionUserResolver resolver)
    {
        if (ctx.Request.Method != AspNetHttpMethods.Get)
            throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "GET required");
        await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
        var tenantId = ctx.GetTenantId();
        var applications = await recruitment.ListApplicationsAsync(tenantId,
            ctx.Request.Query["jobPostId"].FirstOrDefault(),
            ctx.Request.Query["stage"].FirstOrDefault(),
            ctx.Request.Query["search"].FirstOrDefault(),
            ctx.RequestAborted);
        return FapiResult.OkMirrored(ctx, new { ok = true, applications, count = applications.Count }, 200,
            ("applications", applications));
    }

    private static async Task<IResult> ApplicationByIdAsync(HttpContext ctx, string id, RecruitmentService recruitment, IJwtService jwt, ISessionUserResolver resolver)
    {
        switch (ctx.Request.Method)
        {
            case "GET":
            {
                await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var application = await recruitment.GetApplicationAsync(id, ctx.GetTenantId(), ctx.RequestAborted)
                    ?? throw AppException.NotFound("APPLICATION_NOT_FOUND", "application not found");
                return FapiResult.OkMirrored(ctx, new { ok = true, application }, 200, ("application", application));
            }
            case "PATCH":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var request = await ctx.ReadJsonBodyAsync<PatchApplicationRequest>(null, ctx.RequestAborted);
                var application = await recruitment.PatchApplicationAsync(ctx, actor, id, request, ctx.RequestAborted);
                return FapiResult.OkMirrored(ctx, new { ok = true, application }, 200, ("application", application));
            }
            default:
                throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "GET or PATCH required");
        }
    }

    private static async Task<IResult> ConfirmInterviewAsync(HttpContext ctx, string id, InterviewOfferService service, IJwtService jwt, ISessionUserResolver resolver)
    {
        if (ctx.Request.Method != AspNetHttpMethods.Post)
            throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "POST required");
        var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
        ScheduleInterviewRequest request;
        try { request = await ctx.ReadJsonBodyAsync<ScheduleInterviewRequest>(null, ctx.RequestAborted); }
        catch (AppException) { request = new ScheduleInterviewRequest(); }
        request.ApplicationId = id;
        var schedule = await service.ScheduleAsync(ctx, actor, request, ctx.RequestAborted);
        return FapiResult.OkMirrored(ctx, new { ok = true, schedule, interview = schedule }, 201,
            ("schedule", schedule), ("interview", schedule));
    }

    private static async Task<IResult> CalendarAsync(HttpContext ctx, InterviewOfferService service, IJwtService jwt, ISessionUserResolver resolver)
    {
        switch (ctx.Request.Method)
        {
            case "GET":
            {
                await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var schedules = await service.ListInterviewsAsync(ctx.GetTenantId(), null, ctx.RequestAborted);
                return FapiResult.OkMirrored(ctx, new { ok = true, schedules, interviews = schedules, count = schedules.Count }, 200,
                    ("schedules", schedules), ("interviews", schedules));
            }
            case "POST":
            {
                var actor = await AnyAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var request = await ctx.ReadJsonBodyAsync<ScheduleInterviewRequest>(null, ctx.RequestAborted);
                var schedule = await service.ScheduleAsync(ctx, actor, request, ctx.RequestAborted);
                return FapiResult.OkMirrored(ctx, new { ok = true, schedule, interview = schedule }, 201,
                    ("schedule", schedule), ("interview", schedule));
            }
            default:
                throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "GET or POST required");
        }
    }

    private static async Task<IResult> ListInterviewsAsync(HttpContext ctx, InterviewOfferService service, IJwtService jwt, ISessionUserResolver resolver)
    {
        if (ctx.Request.Method != AspNetHttpMethods.Get)
            throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "GET required");
        await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
        var interviews = await service.ListInterviewsAsync(ctx.GetTenantId(),
            ctx.Request.Query["applicationId"].FirstOrDefault(), ctx.RequestAborted);
        return FapiResult.OkMirrored(ctx, new { ok = true, interviews, schedules = interviews, count = interviews.Count }, 200,
            ("interviews", interviews), ("schedules", interviews));
    }

    private static async Task<IResult> CallInterviewAsync(HttpContext ctx, InterviewOfferService service, IJwtService jwt, ISessionUserResolver resolver)
    {
        if (ctx.Request.Method != AspNetHttpMethods.Post)
            throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "POST required");
        var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
        var request = await ctx.ReadJsonBodyAsync<ScheduleInterviewRequest>(null, ctx.RequestAborted);
        var schedule = await service.ScheduleAsync(ctx, actor, request, ctx.RequestAborted);
        return FapiResult.OkMirrored(ctx, new { ok = true, schedule, interview = schedule }, 201,
            ("schedule", schedule), ("interview", schedule));
    }

    private static async Task<IResult> MyPortalAsync(HttpContext ctx, RecruitmentService recruitment, InterviewOfferService service, IJwtService jwt, ISessionUserResolver resolver)
    {
        if (ctx.Request.Method != AspNetHttpMethods.Get)
            throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "GET required");
        var actor = await AnyAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
        var tenantId = ctx.GetTenantId();
        var applications = string.IsNullOrEmpty(actor.Email)
            ? new List<RecruitmentApplication>()
            : await recruitment.ListApplicationsAsync(tenantId, null, null, actor.Email, ctx.RequestAborted);
        applications = applications.Where(a => string.Equals(a.Email, actor.Email, StringComparison.OrdinalIgnoreCase)).ToList();

        var applicationIds = applications.Select(a => a.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var documents = (await service.ListDocumentsAsync(tenantId, null, ctx.RequestAborted))
            .Where(d => applicationIds.Contains(d.ApplicationId)).ToList();
        var schedules = (await service.ListInterviewsAsync(tenantId, null, ctx.RequestAborted))
            .Where(i => applicationIds.Contains(i.ApplicationId)).ToList();

        return FapiResult.OkMirrored(ctx,
            new { ok = true, applications, documents, schedules },
            200,
            ("applications", applications), ("documents", documents), ("schedules", schedules));
    }

    private static async Task<IResult> MyOfferAsync(HttpContext ctx, InterviewOfferService service, IJwtService jwt, ISessionUserResolver resolver)
    {
        if (ctx.Request.Method != AspNetHttpMethods.Get)
            throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "GET required");
        var actor = await AnyAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
        var offer = string.IsNullOrEmpty(actor.Email)
            ? null
            : await service.GetMyOfferAsync(actor.Email, ctx.GetTenantId(), ctx.RequestAborted);
        return FapiResult.OkMirrored(ctx, new { ok = true, offer }, 200, ("offer", offer));
    }

    private static async Task<IResult> ConfirmOfferAsync(HttpContext ctx, InterviewOfferService service, IJwtService jwt, ISessionUserResolver resolver)
    {
        if (ctx.Request.Method != AspNetHttpMethods.Post)
            throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "POST required");
        var actor = await RecruitmentAuthHelpers.TryAnyAsync(ctx, jwt, resolver);
        var request = await ctx.ReadJsonBodyAsync<ConfirmOfferRequest>(null, ctx.RequestAborted);
        if (actor is null && string.IsNullOrWhiteSpace(request.OfferId) && string.IsNullOrWhiteSpace(request.Email))
            throw AppException.BadRequest("VALIDATION_ERROR", "offerId or email is required");
        var offer = await service.ConfirmOfferAsync(ctx, actor, request, ctx.RequestAborted);
        return FapiResult.OkMirrored(ctx, new { ok = true, offer }, 200, ("offer", offer));
    }

    private static async Task<IResult> OffersAsync(HttpContext ctx, InterviewOfferService service, IJwtService jwt, ISessionUserResolver resolver)
    {
        switch (ctx.Request.Method)
        {
            case "GET":
            {
                await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var offers = await service.ListOffersAsync(ctx.GetTenantId(), ctx.RequestAborted);
                return FapiResult.OkMirrored(ctx, new { ok = true, offers, count = offers.Count }, 200, ("offers", offers));
            }
            case "POST":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var request = await ctx.ReadJsonBodyAsync<CreateOfferRequest>(null, ctx.RequestAborted);
                var offer = await service.CreateOfferAsync(ctx, actor, request, ctx.RequestAborted);
                return FapiResult.OkMirrored(ctx, new { ok = true, offer }, 201, ("offer", offer));
            }
            default:
                throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "GET or POST required");
        }
    }

    private static async Task<IResult> CreateDocumentAsync(HttpContext ctx, InterviewOfferService service, IJwtService jwt, ISessionUserResolver resolver)
    {
        if (ctx.Request.Method != AspNetHttpMethods.Post)
            throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "POST required");
        var actor = await AnyAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
        var request = await ctx.ReadJsonBodyAsync<CreateDocumentRequest>(null, ctx.RequestAborted);
        var document = await service.CreateDocumentAsync(ctx, actor, request, ctx.RequestAborted);
        return FapiResult.OkMirrored(ctx, new { ok = true, document }, 201, ("document", document));
    }

    private static async Task<IResult> CandidateDocumentsAsync(HttpContext ctx, InterviewOfferService service, IJwtService jwt, ISessionUserResolver resolver)
    {
        if (ctx.Request.Method != AspNetHttpMethods.Post)
            throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "POST required");
        var actor = await AnyAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
        var request = await ctx.ReadJsonBodyAsync<CandidateDocumentsRequest>(null, ctx.RequestAborted);
        var documents = await service.UploadCandidateDocumentsAsync(ctx, actor, request, ctx.RequestAborted);
        return FapiResult.OkMirrored(ctx, new { ok = true, documents, count = documents.Count }, 201, ("documents", documents));
    }

    private static async Task<IResult> DocumentsByApplicationAsync(HttpContext ctx, string id, InterviewOfferService service, IJwtService jwt, ISessionUserResolver resolver)
    {
        if (ctx.Request.Method != AspNetHttpMethods.Get)
            throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "GET required");
        await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
        var documents = await service.ListDocumentsAsync(ctx.GetTenantId(), id, ctx.RequestAborted);
        return FapiResult.OkMirrored(ctx, new { ok = true, documents, count = documents.Count }, 200, ("documents", documents));
    }

    private static async Task<IResult> DocumentByIdAsync(HttpContext ctx, string id, InterviewOfferService service, IJwtService jwt, ISessionUserResolver resolver)
    {
        if (ctx.Request.Method != AspNetHttpMethods.Delete)
            throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "DELETE required");
        var actor = await AnyAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
        await service.DeleteDocumentAsync(ctx, actor, id, ctx.RequestAborted);
        return FapiResult.Ok(ctx, new { ok = true, id, softDeleted = true });
    }

    private static async Task<IResult> InterviewPassAsync(HttpContext ctx, RecruitmentService recruitment, InterviewOfferService service, IJwtService jwt, ISessionUserResolver resolver)
    {
        if (ctx.Request.Method is not ("GET" or "POST"))
            throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "GET or POST required");
        var actor = await AnyAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
        var tenantId = ctx.GetTenantId();

        string? applicationId = null;
        if (ctx.Request.Method == AspNetHttpMethods.Post)
        {
            var request = await ctx.ReadJsonBodyAsync<InterviewPassRequest>(null, ctx.RequestAborted);
            applicationId = request.ApplicationId;
        }
        applicationId ??= ctx.Request.Query["applicationId"].FirstOrDefault();

        RecruitmentApplication? application = null;
        if (!string.IsNullOrWhiteSpace(applicationId))
        {
            application = await recruitment.GetApplicationAsync(applicationId, tenantId, ctx.RequestAborted)
                ?? throw AppException.NotFound("APPLICATION_NOT_FOUND", "application not found");
            InterviewOfferService.EnsureCanAccess(actor, application);
        }
        else
        {
            var mine = await recruitment.ListApplicationsAsync(tenantId, null, null, actor.Email, ctx.RequestAborted);
            application = mine.FirstOrDefault(a => string.Equals(a.Email, actor.Email, StringComparison.OrdinalIgnoreCase))
                ?? throw AppException.NotFound("APPLICATION_NOT_FOUND", "no application found for this account");
        }

        var interviews = await service.ListInterviewsAsync(tenantId, application.Id, ctx.RequestAborted);
        var upcoming = interviews.LastOrDefault()
            ?? throw AppException.NotFound("INTERVIEW_NOT_FOUND", "no interview scheduled for this application");

        var pass = new
        {
            id = upcoming.Id,
            passCode = "PASS-" + upcoming.Id[..8].ToUpperInvariant(),
            applicationId = application.Id,
            applicationNo = application.ApplicationNo,
            candidateName = application.FullName,
            roleTitle = application.RoleTitle,
            interviewDate = upcoming.InterviewDate,
            interviewTime = upcoming.InterviewTime,
            interviewMode = upcoming.InterviewMode,
            venue = upcoming.Venue,
            round = upcoming.Round
        };
        return FapiResult.OkMirrored(ctx, new { ok = true, pass }, 200, ("pass", pass));
    }

    private static async Task<IResult> ResignationAsync(HttpContext ctx, InterviewOfferService service, IJwtService jwt, ISessionUserResolver resolver)
    {
        if (ctx.Request.Method != AspNetHttpMethods.Post)
            throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "POST required");
        var actor = await RecruitmentAuthHelpers.TryAnyAsync(ctx, jwt, resolver);
        var request = await ctx.ReadJsonBodyAsync<ResignationRequest>(null, ctx.RequestAborted);
        var id = await service.SubmitResignationAsync(ctx, actor, request, ctx.RequestAborted);
        return FapiResult.OkMirrored(ctx, new { ok = true, id }, 201, ("id", id));
    }
}
