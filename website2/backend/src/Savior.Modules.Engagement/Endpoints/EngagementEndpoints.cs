using Microsoft.AspNetCore.Http;
using AspNetHttpMethods = Microsoft.AspNetCore.Http.HttpMethods;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Savior.BuildingBlocks.Authorization;
using Savior.BuildingBlocks.Errors;
using Savior.BuildingBlocks.Http;
using Savior.BuildingBlocks.Security;
using Savior.Modules.Engagement.Services;

namespace Savior.Modules.Engagement.Endpoints;

public static class EngagementEndpoints
{
    private static readonly string[] AllMethods = ["GET", "POST", "PUT", "PATCH", "DELETE"];

    public static void Map(IEndpointRouteBuilder endpoints)
    {
        // ---------- Surveys ----------
        endpoints.MapMethods("/api/v3/engagement/surveys", AllMethods, HandleSurveysAsync);
        endpoints.MapMethods("/api/v3/engagement/surveys/{id}", AllMethods, HandleSurveyByIdAsync);
        endpoints.MapMethods("/api/v3/engagement/surveys/{surveyId}/sections", AllMethods, HandleSurveySectionsAsync);
        endpoints.MapMethods("/api/v3/engagement/survey-sections/{id}", AllMethods, HandleSurveySectionByIdAsync);
        endpoints.MapMethods("/api/v3/engagement/survey-sections/{sectionId}/questions", AllMethods, HandleSurveyQuestionsAsync);
        endpoints.MapMethods("/api/v3/engagement/survey-questions/{id}", AllMethods, HandleSurveyQuestionByIdAsync);
        endpoints.MapMethods("/api/v3/engagement/surveys/{surveyId}/responses", AllMethods, HandleSurveyResponsesAsync);
        endpoints.MapMethods("/api/v3/engagement/survey-responses/{id}", AllMethods, HandleSurveyResponseByIdAsync);
        endpoints.MapMethods("/api/v3/engagement/survey-responses/{responseId}/answers", AllMethods, HandleSurveyAnswersAsync);

        // ---------- Polls ----------
        endpoints.MapMethods("/api/v3/engagement/polls", AllMethods, HandlePollsAsync);
        endpoints.MapMethods("/api/v3/engagement/polls/{id}", AllMethods, HandlePollByIdAsync);
        endpoints.MapMethods("/api/v3/engagement/polls/{pollId}/options", AllMethods, HandlePollOptionsAsync);
        endpoints.MapMethods("/api/v3/engagement/poll-options/{id}", AllMethods, HandlePollOptionByIdAsync);
        endpoints.MapMethods("/api/v3/engagement/polls/{pollId}/votes", AllMethods, HandlePollVotesAsync);

        // ---------- Rewards & Recognition ----------
        endpoints.MapMethods("/api/v3/engagement/rewards", AllMethods, HandleRewardsAsync);
        endpoints.MapMethods("/api/v3/engagement/rewards/{id}", AllMethods, HandleRewardByIdAsync);
        endpoints.MapMethods("/api/v3/engagement/recognitions", AllMethods, HandleRecognitionsAsync);
        endpoints.MapMethods("/api/v3/engagement/recognitions/{id}", AllMethods, HandleRecognitionByIdAsync);
        endpoints.MapMethods("/api/v3/engagement/users/{userId}/points", AllMethods, HandleUserPointsAsync);
        endpoints.MapMethods("/api/v3/engagement/users/{userId}/points/transactions", AllMethods, HandlePointsTransactionsAsync);
        endpoints.MapMethods("/api/v3/engagement/redemptions", AllMethods, HandleRedemptionsAsync);
        endpoints.MapMethods("/api/v3/engagement/redemptions/{id}", AllMethods, HandleRedemptionByIdAsync);
        endpoints.MapMethods("/api/v3/engagement/badges", AllMethods, HandleBadgesAsync);
        endpoints.MapMethods("/api/v3/engagement/badges/{id}", AllMethods, HandleBadgeByIdAsync);

        // ---------- Grievance / Helpdesk Tickets ----------
        endpoints.MapMethods("/api/v3/engagement/tickets", AllMethods, HandleTicketsAsync);
        endpoints.MapMethods("/api/v3/engagement/tickets/{id}", AllMethods, HandleTicketByIdAsync);
        endpoints.MapMethods("/api/v3/engagement/tickets/{ticketId}/comments", AllMethods, HandleTicketCommentsAsync);
        endpoints.MapMethods("/api/v3/engagement/ticket-comments/{id}", AllMethods, HandleTicketCommentByIdAsync);
        endpoints.MapMethods("/api/v3/engagement/tickets/{ticketId}/assignments", AllMethods, HandleTicketAssignmentsAsync);
        endpoints.MapMethods("/api/v3/engagement/tickets/{ticketId}/escalations", AllMethods, HandleTicketEscalationsAsync);
        endpoints.MapMethods("/api/v3/engagement/sla-policies", AllMethods, HandleSlaPoliciesAsync);
        endpoints.MapMethods("/api/v3/engagement/sla-policies/{id}", AllMethods, HandleSlaPolicyByIdAsync);
    }

    // ==================== SURVEYS ====================
    private static async Task<IResult> HandleSurveysAsync(HttpContext ctx, EngagementService svc, IJwtService jwt, ISessionUserResolver resolver)
    {
        switch (ctx.Request.Method)
        {
            case "GET":
            {
                await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var tenantId = ctx.GetTenantId();
                var includeInactive = ctx.Request.Query["includeInactive"].ToString() == "true";
                var list = await svc.ListSurveysAsync(tenantId, includeInactive, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, surveys = list, count = list.Count });
            }
            case "POST":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var req = await ctx.ReadJsonBodyAsync<CreateSurveyRequest>(null, ctx.RequestAborted);
                var created = await svc.CreateSurveyAsync(ctx, actor, req, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, survey = created }, status: 201);
            }
            default:
                throw new NotImplementedException();
        }
    }

    private static async Task<IResult> HandleSurveyByIdAsync(HttpContext ctx, string id, EngagementService svc, IJwtService jwt, ISessionUserResolver resolver)
    {
        if (string.IsNullOrEmpty(id))
            throw new NotImplementedException();

        switch (ctx.Request.Method)
        {
            case "PATCH":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var req = await ctx.ReadJsonBodyAsync<UpdateSurveyRequest>(null, ctx.RequestAborted);
                var updated = await svc.UpdateSurveyAsync(ctx, actor, id, req, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, survey = updated });
            }
            case "DELETE":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                await svc.DeleteSurveyAsync(ctx, actor, id, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, id, softDeleted = true });
            }
            default:
                throw new NotImplementedException();
        }
    }

    // ---------- Survey sections ----------
    private static async Task<IResult> HandleSurveySectionsAsync(HttpContext ctx, string surveyId, EngagementService svc, IJwtService jwt, ISessionUserResolver resolver)
    {
        switch (ctx.Request.Method)
        {
            case "GET":
            {
                await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var tenantId = ctx.GetTenantId();
                var list = await svc.ListSurveySectionsAsync(surveyId, tenantId, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, sections = list, count = list.Count });
            }
            case "POST":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var req = await ctx.ReadJsonBodyAsync<CreateSurveySectionRequest>(null, ctx.RequestAborted);
                var created = await svc.CreateSurveySectionAsync(ctx, actor, surveyId, req, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, section = created }, status: 201);
            }
            default:
                throw new NotImplementedException();
        }
    }

    private static async Task<IResult> HandleSurveySectionByIdAsync(HttpContext ctx, string id, EngagementService svc, IJwtService jwt, ISessionUserResolver resolver)
    {
        if (string.IsNullOrEmpty(id))
            throw new NotImplementedException();

        switch (ctx.Request.Method)
        {
            case "PATCH":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var req = await ctx.ReadJsonBodyAsync<UpdateSurveySectionRequest>(null, ctx.RequestAborted);
                var updated = await svc.UpdateSurveySectionAsync(ctx, actor, id, req, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, section = updated });
            }
            case "DELETE":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                await svc.DeleteSurveySectionAsync(ctx, actor, id, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, id });
            }
            default:
                throw new NotImplementedException();
        }
    }

    // ---------- Survey questions ----------
    private static async Task<IResult> HandleSurveyQuestionsAsync(HttpContext ctx, string sectionId, EngagementService svc, IJwtService jwt, ISessionUserResolver resolver)
    {
        switch (ctx.Request.Method)
        {
            case "GET":
            {
                await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var tenantId = ctx.GetTenantId();
                var list = await svc.ListSurveyQuestionsAsync(sectionId, tenantId, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, questions = list, count = list.Count });
            }
            case "POST":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var req = await ctx.ReadJsonBodyAsync<CreateSurveyQuestionRequest>(null, ctx.RequestAborted);
                var created = await svc.CreateSurveyQuestionAsync(ctx, actor, sectionId, req, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, question = created }, status: 201);
            }
            default:
                throw new NotImplementedException();
        }
    }

    private static async Task<IResult> HandleSurveyQuestionByIdAsync(HttpContext ctx, string id, EngagementService svc, IJwtService jwt, ISessionUserResolver resolver)
    {
        if (string.IsNullOrEmpty(id))
            throw new NotImplementedException();

        switch (ctx.Request.Method)
        {
            case "PATCH":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var req = await ctx.ReadJsonBodyAsync<UpdateSurveyQuestionRequest>(null, ctx.RequestAborted);
                var updated = await svc.UpdateSurveyQuestionAsync(ctx, actor, id, req, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, question = updated });
            }
            case "DELETE":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                await svc.DeleteSurveyQuestionAsync(ctx, actor, id, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, id });
            }
            default:
                throw new NotImplementedException();
        }
    }

    // ---------- Survey responses ----------
    private static async Task<IResult> HandleSurveyResponsesAsync(HttpContext ctx, string surveyId, EngagementService svc, IJwtService jwt, ISessionUserResolver resolver)
    {
        switch (ctx.Request.Method)
        {
            case "GET":
            {
                await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var respondentId = ctx.Request.Query["respondentId"].ToString();
                var status = ctx.Request.Query["status"].ToString();
                var list = await svc.ListSurveyResponsesAsync(surveyId,
                    string.IsNullOrEmpty(respondentId) ? null : respondentId,
                    string.IsNullOrEmpty(status) ? null : status,
                    ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, responses = list, count = list.Count });
            }
            case "POST":
            {
                var actor = await AnyAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var req = await ctx.ReadJsonBodyAsync<CreateSurveyResponseRequest>(null, ctx.RequestAborted);
                var created = await svc.CreateSurveyResponseAsync(ctx, actor, req, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, response = created }, status: 201);
            }
            default:
                throw new NotImplementedException();
        }
    }

    private static async Task<IResult> HandleSurveyResponseByIdAsync(HttpContext ctx, string id, EngagementService svc, IJwtService jwt, ISessionUserResolver resolver)
    {
        if (string.IsNullOrEmpty(id))
            throw new NotImplementedException();

        switch (ctx.Request.Method)
        {
            case "PATCH":
            {
                var actor = await AnyAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var req = await ctx.ReadJsonBodyAsync<UpdateSurveyResponseRequest>(null, ctx.RequestAborted);
                var updated = await svc.UpdateSurveyResponseAsync(ctx, actor, id, req, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, response = updated });
            }
            default:
                throw new NotImplementedException();
        }
    }

    // ---------- Survey answers ----------
    private static async Task<IResult> HandleSurveyAnswersAsync(HttpContext ctx, string responseId, EngagementService svc, IJwtService jwt, ISessionUserResolver resolver)
    {
        switch (ctx.Request.Method)
        {
            case "GET":
            {
                await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var tenantId = ctx.GetTenantId();
                var list = await svc.ListSurveyAnswersAsync(responseId, tenantId, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, answers = list, count = list.Count });
            }
            case "POST":
            {
                var actor = await AnyAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var req = await ctx.ReadJsonBodyAsync<CreateSurveyAnswerRequest>(null, ctx.RequestAborted);
                var created = await svc.CreateSurveyAnswerAsync(ctx, actor, req, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, answer = created }, status: 201);
            }
            default:
                throw new NotImplementedException();
        }
    }

    // ==================== POLLS ====================
    private static async Task<IResult> HandlePollsAsync(HttpContext ctx, EngagementService svc, IJwtService jwt, ISessionUserResolver resolver)
    {
        switch (ctx.Request.Method)
        {
            case "GET":
            {
                await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var tenantId = ctx.GetTenantId();
                var includeInactive = ctx.Request.Query["includeInactive"].ToString() == "true";
                var list = await svc.ListPollsAsync(tenantId, includeInactive, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, polls = list, count = list.Count });
            }
            case "POST":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var req = await ctx.ReadJsonBodyAsync<CreatePollRequest>(null, ctx.RequestAborted);
                var created = await svc.CreatePollAsync(ctx, actor, req, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, poll = created }, status: 201);
            }
            default:
                throw new NotImplementedException();
        }
    }

    private static async Task<IResult> HandlePollByIdAsync(HttpContext ctx, string id, EngagementService svc, IJwtService jwt, ISessionUserResolver resolver)
    {
        if (string.IsNullOrEmpty(id))
            throw new NotImplementedException();

        switch (ctx.Request.Method)
        {
            case "PATCH":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var req = await ctx.ReadJsonBodyAsync<UpdatePollRequest>(null, ctx.RequestAborted);
                var updated = await svc.UpdatePollAsync(ctx, actor, id, req, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, poll = updated });
            }
            case "DELETE":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                await svc.DeletePollAsync(ctx, actor, id, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, id, softDeleted = true });
            }
            default:
                throw new NotImplementedException();
        }
    }

    // ---------- Poll options ----------
    private static async Task<IResult> HandlePollOptionsAsync(HttpContext ctx, string pollId, EngagementService svc, IJwtService jwt, ISessionUserResolver resolver)
    {
        switch (ctx.Request.Method)
        {
            case "GET":
            {
                await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var tenantId = ctx.GetTenantId();
                var list = await svc.ListPollOptionsAsync(pollId, tenantId, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, options = list, count = list.Count });
            }
            case "POST":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var req = await ctx.ReadJsonBodyAsync<CreatePollOptionRequest>(null, ctx.RequestAborted);
                var created = await svc.CreatePollOptionAsync(ctx, actor, pollId, req, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, option = created }, status: 201);
            }
            default:
                throw new NotImplementedException();
        }
    }

    private static async Task<IResult> HandlePollOptionByIdAsync(HttpContext ctx, string id, EngagementService svc, IJwtService jwt, ISessionUserResolver resolver)
    {
        if (string.IsNullOrEmpty(id))
            throw new NotImplementedException();

        switch (ctx.Request.Method)
        {
            case "PATCH":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var req = await ctx.ReadJsonBodyAsync<UpdatePollOptionRequest>(null, ctx.RequestAborted);
                var updated = await svc.UpdatePollOptionAsync(ctx, actor, id, req, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, option = updated });
            }
            case "DELETE":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                await svc.DeletePollOptionAsync(ctx, actor, id, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, id });
            }
            default:
                throw new NotImplementedException();
        }
    }

    // ---------- Poll votes ----------
    private static async Task<IResult> HandlePollVotesAsync(HttpContext ctx, string pollId, EngagementService svc, IJwtService jwt, ISessionUserResolver resolver)
    {
        switch (ctx.Request.Method)
        {
            case "GET":
            {
                await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var voterId = ctx.Request.Query["voterId"].ToString();
                var list = await svc.ListPollVotesAsync(pollId, string.IsNullOrEmpty(voterId) ? null : voterId, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, votes = list, count = list.Count });
            }
            case "POST":
            {
                var actor = await AnyAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var req = await ctx.ReadJsonBodyAsync<CreatePollVoteRequest>(null, ctx.RequestAborted);
                var created = await svc.CreatePollVoteAsync(ctx, actor, req, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, vote = created }, status: 201);
            }
            default:
                throw new NotImplementedException();
        }
    }

    // ==================== REWARDS ====================
    private static async Task<IResult> HandleRewardsAsync(HttpContext ctx, EngagementService svc, IJwtService jwt, ISessionUserResolver resolver)
    {
        switch (ctx.Request.Method)
        {
            case "GET":
            {
                await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var tenantId = ctx.GetTenantId();
                var includeInactive = ctx.Request.Query["includeInactive"].ToString() == "true";
                var list = await svc.ListRewardsAsync(tenantId, includeInactive, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, rewards = list, count = list.Count });
            }
            case "POST":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var req = await ctx.ReadJsonBodyAsync<CreateRewardRequest>(null, ctx.RequestAborted);
                var created = await svc.CreateRewardAsync(ctx, actor, req, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, reward = created }, status: 201);
            }
            default:
                throw new NotImplementedException();
        }
    }

    private static async Task<IResult> HandleRewardByIdAsync(HttpContext ctx, string id, EngagementService svc, IJwtService jwt, ISessionUserResolver resolver)
    {
        if (string.IsNullOrEmpty(id))
            throw new NotImplementedException();

        switch (ctx.Request.Method)
        {
            case "PATCH":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var req = await ctx.ReadJsonBodyAsync<UpdateRewardRequest>(null, ctx.RequestAborted);
                var updated = await svc.UpdateRewardAsync(ctx, actor, id, req, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, reward = updated });
            }
            case "DELETE":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                await svc.DeleteRewardAsync(ctx, actor, id, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, id, softDeleted = true });
            }
            default:
                throw new NotImplementedException();
        }
    }

    // ---------- Recognitions ----------
    private static async Task<IResult> HandleRecognitionsAsync(HttpContext ctx, EngagementService svc, IJwtService jwt, ISessionUserResolver resolver)
    {
        switch (ctx.Request.Method)
        {
            case "GET":
            {
                await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var tenantId = ctx.GetTenantId();
                var fromUserId = ctx.Request.Query["fromUserId"].ToString();
                var toUserId = ctx.Request.Query["toUserId"].ToString();
                var list = await svc.ListRecognitionsAsync(tenantId,
                    string.IsNullOrEmpty(fromUserId) ? null : fromUserId,
                    string.IsNullOrEmpty(toUserId) ? null : toUserId,
                    ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, recognitions = list, count = list.Count });
            }
            case "POST":
            {
                var actor = await AnyAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var req = await ctx.ReadJsonBodyAsync<CreateRecognitionRequest>(null, ctx.RequestAborted);
                var created = await svc.CreateRecognitionAsync(ctx, actor, req, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, recognition = created }, status: 201);
            }
            default:
                throw new NotImplementedException();
        }
    }

    private static async Task<IResult> HandleRecognitionByIdAsync(HttpContext ctx, string id, EngagementService svc, IJwtService jwt, ISessionUserResolver resolver)
    {
        if (string.IsNullOrEmpty(id))
            throw new NotImplementedException();

        switch (ctx.Request.Method)
        {
            case "GET":
            {
                await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var tenantId = ctx.GetTenantId();
                var recognition = await svc.GetRecognitionAsync(id, tenantId, ctx.RequestAborted) ??
                    throw AppException.NotFound("RECOGNITION_NOT_FOUND", "recognition not found");
                return FapiResult.Ok(ctx, new { ok = true, recognition });
            }
            default:
                throw new NotImplementedException();
        }
    }

    // ---------- Points ----------
    private static async Task<IResult> HandleUserPointsAsync(HttpContext ctx, string userId, EngagementService svc, IJwtService jwt, ISessionUserResolver resolver)
    {
        switch (ctx.Request.Method)
        {
            case "GET":
            {
                await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var tenantId = ctx.GetTenantId();
                var points = await svc.GetUserPointsAsync(userId, tenantId, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, points });
            }
            case "POST":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var req = await ctx.ReadJsonBodyAsync<CreatePointsTransactionRequest>(null, ctx.RequestAborted);
                var updated = await svc.AwardPointsAsync(ctx, actor, userId, req.Amount, req.ReferenceType, req.ReferenceId, req.Description, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, points = updated }, status: 201);
            }
            default:
                throw new NotImplementedException();
        }
    }

    private static async Task<IResult> HandlePointsTransactionsAsync(HttpContext ctx, string userId, EngagementService svc, IJwtService jwt, ISessionUserResolver resolver)
    {
        if (ctx.Request.Method != "GET") throw new NotImplementedException();
        await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
        var tenantId = ctx.GetTenantId();
        var list = await svc.ListPointsTransactionsAsync(userId, tenantId, ctx.RequestAborted);
        return FapiResult.Ok(ctx, new { ok = true, transactions = list, count = list.Count });
    }

    // ---------- Redemptions ----------
    private static async Task<IResult> HandleRedemptionsAsync(HttpContext ctx, EngagementService svc, IJwtService jwt, ISessionUserResolver resolver)
    {
        switch (ctx.Request.Method)
        {
            case "GET":
            {
                await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var tenantId = ctx.GetTenantId();
                var userId = ctx.Request.Query["userId"].ToString();
                var status = ctx.Request.Query["status"].ToString();
                var list = await svc.ListRedemptionsAsync(tenantId,
                    string.IsNullOrEmpty(userId) ? null : userId,
                    string.IsNullOrEmpty(status) ? null : status,
                    ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, redemptions = list, count = list.Count });
            }
            case "POST":
            {
                var actor = await AnyAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var req = await ctx.ReadJsonBodyAsync<CreateRedemptionRequest>(null, ctx.RequestAborted);
                var created = await svc.CreateRedemptionAsync(ctx, actor, req, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, redemption = created }, status: 201);
            }
            default:
                throw new NotImplementedException();
        }
    }

    private static async Task<IResult> HandleRedemptionByIdAsync(HttpContext ctx, string id, EngagementService svc, IJwtService jwt, ISessionUserResolver resolver)
    {
        if (string.IsNullOrEmpty(id))
            throw new NotImplementedException();

        switch (ctx.Request.Method)
        {
            case "PATCH":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var req = await ctx.ReadJsonBodyAsync<UpdateRedemptionRequest>(null, ctx.RequestAborted);
                var updated = await svc.UpdateRedemptionAsync(ctx, actor, id, req, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, redemption = updated });
            }
            default:
                throw new NotImplementedException();
        }
    }

    // ---------- Badges ----------
    private static async Task<IResult> HandleBadgesAsync(HttpContext ctx, EngagementService svc, IJwtService jwt, ISessionUserResolver resolver)
    {
        switch (ctx.Request.Method)
        {
            case "GET":
            {
                await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var tenantId = ctx.GetTenantId();
                var includeInactive = ctx.Request.Query["includeInactive"].ToString() == "true";
                var list = await svc.ListBadgesAsync(tenantId, includeInactive, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, badges = list, count = list.Count });
            }
            case "POST":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var req = await ctx.ReadJsonBodyAsync<CreateBadgeRequest>(null, ctx.RequestAborted);
                var created = await svc.CreateBadgeAsync(ctx, actor, req, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, badge = created }, status: 201);
            }
            default:
                throw new NotImplementedException();
        }
    }

    private static async Task<IResult> HandleBadgeByIdAsync(HttpContext ctx, string id, EngagementService svc, IJwtService jwt, ISessionUserResolver resolver)
    {
        if (string.IsNullOrEmpty(id))
            throw new NotImplementedException();

        switch (ctx.Request.Method)
        {
            case "PATCH":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var req = await ctx.ReadJsonBodyAsync<UpdateBadgeRequest>(null, ctx.RequestAborted);
                var updated = await svc.UpdateBadgeAsync(ctx, actor, id, req, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, badge = updated });
            }
            default:
                throw new NotImplementedException();
        }
    }

    // ==================== TICKETS ====================
    private static async Task<IResult> HandleTicketsAsync(HttpContext ctx, EngagementService svc, IJwtService jwt, ISessionUserResolver resolver)
    {
        switch (ctx.Request.Method)
        {
            case "GET":
            {
                await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var tenantId = ctx.GetTenantId();
                var status = ctx.Request.Query["status"].ToString();
                var category = ctx.Request.Query["category"].ToString();
                var requesterId = ctx.Request.Query["requesterId"].ToString();
                var assigneeId = ctx.Request.Query["assigneeId"].ToString();
                var list = await svc.ListTicketsAsync(tenantId,
                    string.IsNullOrEmpty(status) ? null : status,
                    string.IsNullOrEmpty(category) ? null : category,
                    string.IsNullOrEmpty(requesterId) ? null : requesterId,
                    string.IsNullOrEmpty(assigneeId) ? null : assigneeId,
                    ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, tickets = list, count = list.Count });
            }
            case "POST":
            {
                var actor = await AnyAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var req = await ctx.ReadJsonBodyAsync<CreateTicketRequest>(null, ctx.RequestAborted);
                var created = await svc.CreateTicketAsync(ctx, actor, req, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, ticket = created }, status: 201);
            }
            default:
                throw new NotImplementedException();
        }
    }

    private static async Task<IResult> HandleTicketByIdAsync(HttpContext ctx, string id, EngagementService svc, IJwtService jwt, ISessionUserResolver resolver)
    {
        if (string.IsNullOrEmpty(id))
            throw new NotImplementedException();

        switch (ctx.Request.Method)
        {
            case "PATCH":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var req = await ctx.ReadJsonBodyAsync<UpdateTicketRequest>(null, ctx.RequestAborted);
                var updated = await svc.UpdateTicketAsync(ctx, actor, id, req, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, ticket = updated });
            }
            case "DELETE":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                await svc.DeleteTicketAsync(ctx, actor, id, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, id, softDeleted = true });
            }
            default:
                throw new NotImplementedException();
        }
    }

    // ---------- Ticket comments ----------
    private static async Task<IResult> HandleTicketCommentsAsync(HttpContext ctx, string ticketId, EngagementService svc, IJwtService jwt, ISessionUserResolver resolver)
    {
        switch (ctx.Request.Method)
        {
            case "GET":
            {
                await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var tenantId = ctx.GetTenantId();
                var list = await svc.ListTicketCommentsAsync(ticketId, tenantId, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, comments = list, count = list.Count });
            }
            case "POST":
            {
                var actor = await AnyAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var req = await ctx.ReadJsonBodyAsync<CreateTicketCommentRequest>(null, ctx.RequestAborted);
                var created = await svc.CreateTicketCommentAsync(ctx, actor, ticketId, req, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, comment = created }, status: 201);
            }
            default:
                throw new NotImplementedException();
        }
    }

    private static async Task<IResult> HandleTicketCommentByIdAsync(HttpContext ctx, string id, EngagementService svc, IJwtService jwt, ISessionUserResolver resolver)
    {
        if (string.IsNullOrEmpty(id))
            throw new NotImplementedException();

        switch (ctx.Request.Method)
        {
            case "PATCH":
            {
                var actor = await AnyAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var req = await ctx.ReadJsonBodyAsync<UpdateTicketCommentRequest>(null, ctx.RequestAborted);
                var updated = await svc.UpdateTicketCommentAsync(ctx, actor, id, req, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, comment = updated });
            }
            default:
                throw new NotImplementedException();
        }
    }

    // ---------- Ticket assignments ----------
    private static async Task<IResult> HandleTicketAssignmentsAsync(HttpContext ctx, string ticketId, EngagementService svc, IJwtService jwt, ISessionUserResolver resolver)
    {
        switch (ctx.Request.Method)
        {
            case "GET":
            {
                await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var tenantId = ctx.GetTenantId();
                var list = await svc.ListTicketAssignmentsAsync(ticketId, tenantId, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, assignments = list, count = list.Count });
            }
            case "POST":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var req = await ctx.ReadJsonBodyAsync<CreateTicketAssignmentRequest>(null, ctx.RequestAborted);
                var created = await svc.CreateTicketAssignmentAsync(ctx, actor, ticketId, req, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, assignment = created }, status: 201);
            }
            default:
                throw new NotImplementedException();
        }
    }

    // ---------- Ticket escalations ----------
    private static async Task<IResult> HandleTicketEscalationsAsync(HttpContext ctx, string ticketId, EngagementService svc, IJwtService jwt, ISessionUserResolver resolver)
    {
        switch (ctx.Request.Method)
        {
            case "GET":
            {
                await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var tenantId = ctx.GetTenantId();
                var list = await svc.ListTicketEscalationsAsync(ticketId, tenantId, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, escalations = list, count = list.Count });
            }
            case "POST":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var req = await ctx.ReadJsonBodyAsync<CreateTicketEscalationRequest>(null, ctx.RequestAborted);
                var created = await svc.CreateTicketEscalationAsync(ctx, actor, ticketId, req, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, escalation = created }, status: 201);
            }
            default:
                throw new NotImplementedException();
        }
    }

    // ---------- SLA policies ----------
    private static async Task<IResult> HandleSlaPoliciesAsync(HttpContext ctx, EngagementService svc, IJwtService jwt, ISessionUserResolver resolver)
    {
        switch (ctx.Request.Method)
        {
            case "GET":
            {
                await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var tenantId = ctx.GetTenantId();
                var includeInactive = ctx.Request.Query["includeInactive"].ToString() == "true";
                var list = await svc.ListSlaPoliciesAsync(tenantId, includeInactive, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, slaPolicies = list, count = list.Count });
            }
            case "POST":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var req = await ctx.ReadJsonBodyAsync<CreateSlaPolicyRequest>(null, ctx.RequestAborted);
                var created = await svc.CreateSlaPolicyAsync(ctx, actor, req, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, slaPolicy = created }, status: 201);
            }
            default:
                throw new NotImplementedException();
        }
    }

    private static async Task<IResult> HandleSlaPolicyByIdAsync(HttpContext ctx, string id, EngagementService svc, IJwtService jwt, ISessionUserResolver resolver)
    {
        if (string.IsNullOrEmpty(id))
            throw new NotImplementedException();

        switch (ctx.Request.Method)
        {
            case "PATCH":
            {
                var actor = await AdminAuthorizer.AuthorizeAsync(ctx, jwt, resolver, ctx.RequestAborted);
                var req = await ctx.ReadJsonBodyAsync<UpdateSlaPolicyRequest>(null, ctx.RequestAborted);
                var updated = await svc.UpdateSlaPolicyAsync(ctx, actor, id, req, ctx.RequestAborted);
                return FapiResult.Ok(ctx, new { ok = true, slaPolicy = updated });
            }
            default:
                throw new NotImplementedException();
        }
    }
}
