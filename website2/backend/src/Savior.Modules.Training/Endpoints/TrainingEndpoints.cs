using Microsoft.AspNetCore.Http;
using AspNetHttpMethods = Microsoft.AspNetCore.Http.HttpMethods;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Savior.BuildingBlocks.Authorization;
using Savior.BuildingBlocks.Errors;
using Savior.BuildingBlocks.Http;
using Savior.BuildingBlocks.Security;
using Savior.Modules.Training.Domain;
using Savior.Modules.Training.Services;

namespace Savior.Modules.Training.Endpoints;

public static class TrainingEndpoints
{
    private static readonly string[] AllMethods = ["GET", "POST", "PUT", "PATCH", "DELETE"];

    public static void Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapMethods("/api/v3/training/programs", AllMethods, HandleProgramsCollectionAsync);
        endpoints.MapMethods("/api/v3/training/programs/{id}", AllMethods, HandleProgramByIdAsync);
        endpoints.MapMethods("/api/v3/training/catalog", ["GET"], HandleCatalogAsync);
        endpoints.MapGet("/api/v3/training/my-enrollments", HandleMyEnrollmentsAsync);
        endpoints.MapPost("/api/v3/training/{trainingId}/enroll", HandleEnrollAsync);
        endpoints.MapMethods("/api/v3/training/enrollments", AllMethods, HandleEnrollmentsCollectionAsync);
        endpoints.MapMethods("/api/v3/training/enrollments/{id}", AllMethods, HandleEnrollmentByIdAsync);
        endpoints.MapMethods("/api/v3/training/sessions", AllMethods, HandleSessionsCollectionAsync);
        endpoints.MapMethods("/api/v3/training/sessions/{id}", AllMethods, HandleSessionByIdAsync);
        endpoints.MapMethods("/api/v3/training/feedback", AllMethods, HandleFeedbackCollectionAsync);
        endpoints.MapMethods("/api/v3/training/certificates", AllMethods, HandleCertificatesCollectionAsync);
    }

    private static async Task<IResult> HandleProgramsCollectionAsync(HttpContext ctx, TrainingService service, IJwtService jwt, ISessionUserResolver resolver)
    {
        switch (ctx.Request.Method)
        {
            case "GET":
            {
                await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var tenantId = ctx.GetTenantId();
                var includeInactive = ctx.Request.Query.TryGetValue("includeInactive", out var val) && val == "true";
                var list = await service.ListProgramsAsync(tenantId, includeInactive, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, tenantId, programs = list, count = list.Count });
            }
            case "POST":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var request = await ctx.ReadJsonBodyAsync<CreateTrainingProgramRequest>(16 * 1024, ctx.RequestAborted);
                var program = await service.CreateProgramAsync(ctx, actor, request, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, program }, status: 201);
            }
            default:
                throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "GET or POST required");
        }
    }

    private static async Task<IResult> HandleProgramByIdAsync(HttpContext ctx, string id, TrainingService service, IJwtService jwt, ISessionUserResolver resolver)
    {
        if (string.IsNullOrEmpty(id))
            throw AppException.NotFound("TRAINING_NOT_FOUND", "training program not found");

        switch (ctx.Request.Method)
        {
            case "GET":
            {
                await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var tenantId = ctx.GetTenantId();
                var program = await service.GetProgramAsync(id, tenantId, ctx.RequestAborted);
                if (program is null)
                    throw AppException.NotFound("TRAINING_NOT_FOUND", "training program not found");
                return FapiResult.Ok(ctx, new { ok = true, program });
            }
            case "PATCH":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var tenantId = ctx.GetTenantId();
                var existing = await service.GetProgramAsync(id, tenantId, ctx.RequestAborted);
                if (existing is null)
                    throw AppException.NotFound("TRAINING_NOT_FOUND", "training program not found");
                var request = await ctx.ReadJsonBodyAsync<UpdateTrainingProgramRequest>(null, ctx.RequestAborted);
                var program = await service.UpdateProgramAsync(ctx, actor, id, request, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, program });
            }
            case "DELETE":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var tenantId = ctx.GetTenantId();
                var existing = await service.GetProgramAsync(id, tenantId, ctx.RequestAborted);
                if (existing is null)
                    throw AppException.NotFound("TRAINING_NOT_FOUND", "training program not found");
                await service.DeleteProgramAsync(ctx, actor, id, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, id, softDeleted = true, message = "Training program soft deleted" });
            }
            default:
                throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "GET, PATCH, or DELETE required");
        }
    }

    private static async Task<IResult> HandleCatalogAsync(HttpContext ctx, TrainingService service, IJwtService jwt, ISessionUserResolver resolver)
    {
        await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
        var tenantId = ctx.GetTenantId();
        var includeInactive = ctx.Request.Query.TryGetValue("includeInactive", out var val) && val == "true";
        var list = await service.ListCatalogAsync(tenantId, includeInactive, ctx.RequestAborted);
        return FapiResult.Ok(ctx, new { ok = true, tenantId, programs = list, count = list.Count });
    }

    private static async Task<IResult> HandleEnrollmentsCollectionAsync(HttpContext ctx, TrainingService service, IJwtService jwt, ISessionUserResolver resolver)
    {
        switch (ctx.Request.Method)
        {
            case "GET":
            {
                await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var tenantId = ctx.GetTenantId();
                var trainingId = ctx.Request.Query.TryGetValue("trainingId", out var tVal) ? tVal.ToString() : null;
                var userId = ctx.Request.Query.TryGetValue("userId", out var uVal) ? uVal.ToString() : null;
                var list = await service.ListEnrollmentsAsync(tenantId, trainingId, userId, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, tenantId, enrollments = list, count = list.Count });
            }
            case "POST":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var request = await ctx.ReadJsonBodyAsync<EnrollRequest>(16 * 1024, ctx.RequestAborted);
                var enrollment = await service.CreateEnrollmentAsync(ctx, actor, request, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, enrollment }, status: 201);
            }
            default:
                throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "GET or POST required");
        }
    }

    private static async Task<IResult> HandleEnrollmentByIdAsync(HttpContext ctx, string id, TrainingService service, IJwtService jwt, ISessionUserResolver resolver)
    {
        if (string.IsNullOrEmpty(id))
            throw AppException.NotFound("ENROLLMENT_NOT_FOUND", "enrollment not found");

        switch (ctx.Request.Method)
        {
            case "GET":
            {
                await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var tenantId = ctx.GetTenantId();
                var enrollment = await service.GetEnrollmentAsync(id, tenantId, ctx.RequestAborted);
                if (enrollment is null)
                    throw AppException.NotFound("ENROLLMENT_NOT_FOUND", "enrollment not found");
                return FapiResult.Ok(ctx, new { ok = true, enrollment });
            }
            case "PATCH":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var tenantId = ctx.GetTenantId();
                var existing = await service.GetEnrollmentAsync(id, tenantId, ctx.RequestAborted);
                if (existing is null)
                    throw AppException.NotFound("ENROLLMENT_NOT_FOUND", "enrollment not found");
                var request = await ctx.ReadJsonBodyAsync<UpdateEnrollmentRequest>(null, ctx.RequestAborted);
                var enrollment = await service.UpdateEnrollmentAsync(ctx, actor, id, request, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, enrollment });
            }
            default:
                throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "GET or PATCH required");
        }
    }

    private static async Task<IResult> HandleSessionsCollectionAsync(HttpContext ctx, TrainingService service, IJwtService jwt, ISessionUserResolver resolver)
    {
        switch (ctx.Request.Method)
        {
            case "GET":
            {
                await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var tenantId = ctx.GetTenantId();
                var trainingId = ctx.Request.Query.TryGetValue("trainingId", out var tVal) ? tVal.ToString() : null;
                var list = await service.ListSessionsAsync(tenantId, trainingId, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, tenantId, sessions = list, count = list.Count });
            }
            case "POST":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var request = await ctx.ReadJsonBodyAsync<CreateSessionRequest>(16 * 1024, ctx.RequestAborted);
                var session = await service.CreateSessionAsync(ctx, actor, request, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, session }, status: 201);
            }
            default:
                throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "GET or POST required");
        }
    }

    private static async Task<IResult> HandleSessionByIdAsync(HttpContext ctx, string id, TrainingService service, IJwtService jwt, ISessionUserResolver resolver)
    {
        if (string.IsNullOrEmpty(id))
            throw AppException.NotFound("SESSION_NOT_FOUND", "session not found");

        switch (ctx.Request.Method)
        {
            case "GET":
            {
                await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var tenantId = ctx.GetTenantId();
                var session = await service.GetSessionAsync(id, tenantId, ctx.RequestAborted);
                if (session is null)
                    throw AppException.NotFound("SESSION_NOT_FOUND", "session not found");
                return FapiResult.Ok(ctx, new { ok = true, session });
            }
            default:
                throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "GET required");
        }
    }

    private static async Task<IResult> HandleFeedbackCollectionAsync(HttpContext ctx, TrainingService service, IJwtService jwt, ISessionUserResolver resolver)
    {
        switch (ctx.Request.Method)
        {
            case "GET":
            {
                await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var tenantId = ctx.GetTenantId();
                var enrollmentId = ctx.Request.Query.TryGetValue("enrollmentId", out var eVal) ? eVal.ToString() : null;
                var list = await service.ListFeedbackAsync(tenantId, enrollmentId, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, tenantId, feedback = list, count = list.Count });
            }
            case "POST":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var request = await ctx.ReadJsonBodyAsync<CreateFeedbackRequest>(16 * 1024, ctx.RequestAborted);
                var feedback = await service.CreateFeedbackAsync(ctx, actor, request, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, feedback }, status: 201);
            }
            default:
                throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "GET or POST required");
        }
    }

    private static async Task<IResult> HandleCertificatesCollectionAsync(HttpContext ctx, TrainingService service, IJwtService jwt, ISessionUserResolver resolver)
    {
        switch (ctx.Request.Method)
        {
            case "GET":
            {
                await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var tenantId = ctx.GetTenantId();
                var enrollmentId = ctx.Request.Query.TryGetValue("enrollmentId", out var eVal) ? eVal.ToString() : null;
                if (string.IsNullOrEmpty(enrollmentId))
                    throw AppException.BadRequest("VALIDATION_ERROR", "enrollmentId is required");
                var certificate = await service.GetCertificateAsync(enrollmentId, tenantId, ctx.RequestAborted);
                if (certificate is null)
                    throw AppException.NotFound("CERTIFICATE_NOT_FOUND", "certificate not found");
                return FapiResult.Ok(ctx, new { ok = true, certificate });
            }
            case "POST":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var request = await ctx.ReadJsonBodyAsync<IssueCertificateRequest>(16 * 1024, ctx.RequestAborted);
                var certificate = await service.IssueCertificateAsync(ctx, actor, request, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, certificate }, status: 201);
            }
            default:
                throw AppException.MethodNotAllowed("METHOD_NOT_ALLOWED", "GET or POST required");
        }
    }

    private static async Task<IResult> HandleMyEnrollmentsAsync(HttpContext ctx, TrainingService service, IJwtService jwt, ISessionUserResolver resolver)
    {
        var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
        var tenantId = ctx.GetTenantId();
        var list = await service.ListEnrollmentsAsync(tenantId, null, actor.Id, ctx.RequestAborted);
        return FapiResult.Ok(ctx, new { ok = true, tenantId, enrollments = list, count = list.Count });
    }

    private static async Task<IResult> HandleEnrollAsync(HttpContext ctx, string trainingId, TrainingService service, IJwtService jwt, ISessionUserResolver resolver)
    {
        var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
        var tenantId = ctx.GetTenantId();
        var program = await service.GetProgramAsync(trainingId, tenantId, ctx.RequestAborted);
        if (program is null)
            throw AppException.NotFound("TRAINING_NOT_FOUND", "training program not found");
        if (!program.IsActive)
            throw AppException.BadRequest("TRAINING_NOT_AVAILABLE", "training program is not active");
        if (!program.IsPublished)
            throw AppException.BadRequest("TRAINING_NOT_PUBLISHED", "training program is not published");

        var existing = await service.EnrollmentExistsAsync(trainingId, actor.Id, tenantId, ctx.RequestAborted);
        if (existing)
            throw AppException.Conflict("DUPLICATE_ENROLLMENT", "you are already enrolled in this training");

        var enrolled = await service.CountEnrollmentsAsync(trainingId, tenantId, ctx.RequestAborted);
        if (program.Seats > 0 && enrolled >= program.Seats)
            throw AppException.BadRequest("SEATS_FULL", "no seats left for this training");

        var request = await ctx.ReadJsonBodyAsync<EnrollRequest>(16 * 1024, ctx.RequestAborted);
        var created = await service.CreateEnrollmentAsync(ctx, actor, request, ctx.RequestAborted);
        return FapiResult.Ok(ctx, new { ok = true, enrollment = created }, status: 201);
    }
}