using Npgsql;
using Savior.BuildingBlocks.Common;
using Savior.BuildingBlocks.Tenancy;
using Savior.Infrastructure.Persistence;
using Savior.Modules.Engagement.Domain;

namespace Savior.Modules.Engagement.Data;

public interface IEngagementStore
{
    // ---- Surveys ----
    Task<List<SurveyTemplate>> ListSurveysAsync(string tenantId, bool includeInactive = false, CancellationToken cancellationToken = default);
    Task<SurveyTemplate?> GetSurveyAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<SurveyTemplate> CreateSurveyAsync(SurveyTemplate survey, string actorId, CancellationToken cancellationToken = default);
    Task<SurveyTemplate> UpdateSurveyAsync(SurveyTemplate survey, string actorId, CancellationToken cancellationToken = default);
    Task SoftDeleteSurveyAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default);

    // ---- Survey sections ----
    Task<List<SurveySection>> ListSurveySectionsAsync(string surveyId, string tenantId, CancellationToken cancellationToken = default);
    Task<SurveySection?> GetSurveySectionAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<SurveySection> CreateSurveySectionAsync(SurveySection section, string actorId, CancellationToken cancellationToken = default);
    Task<SurveySection> UpdateSurveySectionAsync(SurveySection section, string actorId, CancellationToken cancellationToken = default);
    Task DeleteSurveySectionAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default);

    // ---- Survey questions ----
    Task<List<SurveyQuestion>> ListSurveyQuestionsAsync(string sectionId, string tenantId, CancellationToken cancellationToken = default);
    Task<SurveyQuestion?> GetSurveyQuestionAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<SurveyQuestion> CreateSurveyQuestionAsync(SurveyQuestion question, string actorId, CancellationToken cancellationToken = default);
    Task<SurveyQuestion> UpdateSurveyQuestionAsync(SurveyQuestion question, string actorId, CancellationToken cancellationToken = default);
    Task DeleteSurveyQuestionAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default);

    // ---- Survey responses ----
    Task<List<SurveyResponse>> ListSurveyResponsesAsync(string surveyId, string? respondentId = null, string? status = null, CancellationToken cancellationToken = default);
    Task<SurveyResponse?> GetSurveyResponseAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<SurveyResponse> CreateSurveyResponseAsync(SurveyResponse response, string actorId, CancellationToken cancellationToken = default);
    Task<SurveyResponse> UpdateSurveyResponseAsync(SurveyResponse response, string actorId, CancellationToken cancellationToken = default);

    // ---- Survey answers ----
    Task<List<SurveyAnswer>> ListSurveyAnswersAsync(string responseId, string tenantId, CancellationToken cancellationToken = default);
    Task<SurveyAnswer> CreateSurveyAnswerAsync(SurveyAnswer answer, string actorId, CancellationToken cancellationToken = default);

    // ---- Polls ----
    Task<List<Poll>> ListPollsAsync(string tenantId, bool includeInactive = false, CancellationToken cancellationToken = default);
    Task<Poll?> GetPollAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<Poll> CreatePollAsync(Poll poll, string actorId, CancellationToken cancellationToken = default);
    Task<Poll> UpdatePollAsync(Poll poll, string actorId, CancellationToken cancellationToken = default);
    Task SoftDeletePollAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default);

    // ---- Poll options ----
    Task<List<PollOption>> ListPollOptionsAsync(string pollId, string tenantId, CancellationToken cancellationToken = default);
    Task<PollOption?> GetPollOptionAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<PollOption> CreatePollOptionAsync(PollOption option, string actorId, CancellationToken cancellationToken = default);
    Task<PollOption> UpdatePollOptionAsync(PollOption option, string actorId, CancellationToken cancellationToken = default);
    Task DeletePollOptionAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default);

    // ---- Poll votes ----
    Task<List<PollVote>> ListPollVotesAsync(string pollId, string? voterId = null, CancellationToken cancellationToken = default);
    Task<PollVote?> GetPollVoteAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<PollVote> CreatePollVoteAsync(PollVote vote, string actorId, CancellationToken cancellationToken = default);
    Task<PollVote?> GetExistingVoteAsync(string pollId, string voterId, CancellationToken cancellationToken = default);

    // ---- Rewards ----
    Task<List<RewardCatalog>> ListRewardsAsync(string tenantId, bool includeInactive = false, CancellationToken cancellationToken = default);
    Task<RewardCatalog?> GetRewardAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<RewardCatalog> CreateRewardAsync(RewardCatalog reward, string actorId, CancellationToken cancellationToken = default);
    Task<RewardCatalog> UpdateRewardAsync(RewardCatalog reward, string actorId, CancellationToken cancellationToken = default);
    Task SoftDeleteRewardAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default);

    // ---- Recognitions ----
    Task<List<Recognition>> ListRecognitionsAsync(string tenantId, string? fromUserId = null, string? toUserId = null, CancellationToken cancellationToken = default);
    Task<Recognition?> GetRecognitionAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<Recognition> CreateRecognitionAsync(Recognition recognition, string actorId, CancellationToken cancellationToken = default);

    // ---- User points ----
    Task<UserPoints?> GetUserPointsAsync(string userId, string tenantId, CancellationToken cancellationToken = default);
    Task<UserPoints> UpsertUserPointsAsync(UserPoints points, string actorId, CancellationToken cancellationToken = default);
    Task<List<PointsTransaction>> ListPointsTransactionsAsync(string userId, string tenantId, CancellationToken cancellationToken = default);
    Task<PointsTransaction> CreatePointsTransactionAsync(PointsTransaction tx, string actorId, CancellationToken cancellationToken = default);

    // ---- Reward redemptions ----
    Task<List<RewardRedemption>> ListRedemptionsAsync(string tenantId, string? userId = null, string? status = null, CancellationToken cancellationToken = default);
    Task<RewardRedemption?> GetRedemptionAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<RewardRedemption> CreateRedemptionAsync(RewardRedemption redemption, string actorId, CancellationToken cancellationToken = default);
    Task<RewardRedemption> UpdateRedemptionAsync(RewardRedemption redemption, string actorId, CancellationToken cancellationToken = default);

    // ---- Badges ----
    Task<List<Badge>> ListBadgesAsync(string tenantId, bool includeInactive = false, CancellationToken cancellationToken = default);
    Task<Badge?> GetBadgeAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<Badge> CreateBadgeAsync(Badge badge, string actorId, CancellationToken cancellationToken = default);
    Task<Badge> UpdateBadgeAsync(Badge badge, string actorId, CancellationToken cancellationToken = default);

    // ---- Tickets ----
    Task<List<Ticket>> ListTicketsAsync(string tenantId, string? status = null, string? category = null, string? requesterId = null, string? assigneeId = null, CancellationToken cancellationToken = default);
    Task<Ticket?> GetTicketAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<Ticket> CreateTicketAsync(Ticket ticket, string actorId, CancellationToken cancellationToken = default);
    Task<Ticket> UpdateTicketAsync(Ticket ticket, string actorId, CancellationToken cancellationToken = default);
    Task SoftDeleteTicketAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default);

    // ---- Ticket comments ----
    Task<List<TicketComment>> ListTicketCommentsAsync(string ticketId, string tenantId, CancellationToken cancellationToken = default);
    Task<TicketComment> CreateTicketCommentAsync(TicketComment comment, string actorId, CancellationToken cancellationToken = default);
    Task<TicketComment> UpdateTicketCommentAsync(TicketComment comment, string actorId, CancellationToken cancellationToken = default);

    // ---- Ticket assignments ----
    Task<List<TicketAssignmentHistory>> ListTicketAssignmentsAsync(string ticketId, string tenantId, CancellationToken cancellationToken = default);
    Task<TicketAssignmentHistory> CreateTicketAssignmentAsync(TicketAssignmentHistory assignment, string actorId, CancellationToken cancellationToken = default);

    // ---- Ticket escalations ----
    Task<List<TicketEscalation>> ListTicketEscalationsAsync(string ticketId, string tenantId, CancellationToken cancellationToken = default);
    Task<TicketEscalation> CreateTicketEscalationAsync(TicketEscalation escalation, string actorId, CancellationToken cancellationToken = default);

    // ---- SLA policies ----
    Task<List<SlaPolicy>> ListSlaPoliciesAsync(string tenantId, bool includeInactive = false, CancellationToken cancellationToken = default);
    Task<SlaPolicy?> GetSlaPolicyAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<SlaPolicy> CreateSlaPolicyAsync(SlaPolicy policy, string actorId, CancellationToken cancellationToken = default);
    Task<SlaPolicy> UpdateSlaPolicyAsync(SlaPolicy policy, string actorId, CancellationToken cancellationToken = default);
}

public sealed partial class EngagementRepository : IEngagementStore
{
    private const string SurveySelect = """
        SELECT id, code, title, description, survey_type, status, is_anonymous, allow_multiple_responses,
            start_date, end_date, target_audience, tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''),
            created_date, updated_date, created_at, updated_at, deleted_at
        FROM engagement_surveys
        """;

    private const string SectionSelect = """
        SELECT id, survey_id, title, description, sort_order, is_required, tenant_id, COALESCE(created_id, ''), created_date
        FROM engagement_survey_sections
        """;

    private const string QuestionSelect = """
        SELECT id, section_id, title, description, question_type, options, is_required, min_value, max_value,
            sort_order, weight, tenant_id, COALESCE(created_id, ''), created_date
        FROM engagement_survey_questions
        """;

    private const string ResponseSelect = """
        SELECT id, survey_id, respondent_id, respondent_name, status, submitted_at, tenant_id, COALESCE(created_id, ''),
            created_date, updated_at
        FROM engagement_survey_responses
        """;

    private const string AnswerSelect = """
        SELECT id, response_id, question_id, answer_text, answer_value, selected_option_ids, tenant_id, COALESCE(created_id, ''), created_date
        FROM engagement_survey_answers
        """;

    private const string PollSelect = """
        SELECT id, code, title, description, poll_type, status, start_date, end_date, allow_anonymous, allow_vote_change,
            max_votes_per_user, target_audience, tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''),
            created_date, updated_date, created_at, updated_at, deleted_at
        FROM engagement_polls
        """;

    private const string OptionSelect = """
        SELECT id, poll_id, title, description, sort_order, color, tenant_id, COALESCE(created_id, ''), created_date
        FROM engagement_poll_options
        """;

    private const string VoteSelect = """
        SELECT id, poll_id, option_id, voter_id, voter_ip, tenant_id, created_at
        FROM engagement_poll_votes
        """;

    private const string RewardSelect = """
        SELECT id, code, title, description, category, cost_points, stock_quantity, is_active, start_date, end_date,
            image_url, terms, tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date,
            created_at, updated_at, deleted_at
        FROM engagement_rewards
        """;

    private const string RecognitionSelect = """
        SELECT id, code, title, message, recognition_type, from_user_id, from_user_name, to_user_id, to_user_name,
            points_awarded, badge_id, visibility, status, tenant_id, COALESCE(created_id, ''), created_date
        FROM engagement_recognitions
        """;

    private const string UserPointsSelect = """
        SELECT id, user_id, tenant_id, total_points, available_points, lifetime_earned, last_updated
        FROM engagement_user_points
        """;

    private const string PointsTxSelect = """
        SELECT id, user_id, type, amount, reference_type, reference_id, description, balance_after, tenant_id,
            COALESCE(created_id, ''), created_at
        FROM engagement_points_transactions
        """;

    private const string RedemptionSelect = """
        SELECT id, user_id, reward_id, reward_title, cost_points, status, COALESCE(approved_by, ''),
            COALESCE(approved_by_name, ''), approved_at, fulfilled_at, COALESCE(tracking_number, ''), COALESCE(notes, ''),
            tenant_id, COALESCE(created_id, ''), created_date, updated_at
        FROM engagement_reward_redemptions
        """;

    private const string BadgeSelect = """
        SELECT id, code, name, description, image_url, criteria, points_value, is_active, tenant_id,
            COALESCE(created_id, ''), created_date
        FROM engagement_badges
        """;

    private const string TicketSelect = """
        SELECT id, ticket_number, title, description, category, priority, status, requester_id, requester_name,
            requester_email, COALESCE(assignee_id, ''), COALESCE(assignee_name, ''), COALESCE(department, ''),
            COALESCE(location, ''), sla_due_at, first_response_at, resolved_at, closed_at, satisfaction_rating,
            COALESCE(satisfaction_comment, ''), tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''),
            created_date, updated_date, created_at, updated_at, deleted_at
        FROM engagement_tickets
        """;

    private const string CommentSelect = """
        SELECT id, ticket_id, author_id, author_name, author_role, comment_type, body, is_edited, tenant_id,
            COALESCE(created_id, ''), created_date, updated_at
        FROM engagement_ticket_comments
        """;

    private const string AssignmentSelect = """
        SELECT id, ticket_id, assigned_to_id, assigned_to_name, assigned_by_id, assigned_by_name, reason, assigned_at, tenant_id
        FROM engagement_ticket_assignments
        """;

    private const string EscalationSelect = """
        SELECT id, ticket_id, escalated_to_id, escalated_to_name, escalated_by_id, escalated_by_name, reason, escalated_at, tenant_id
        FROM engagement_ticket_escalations
        """;

    private const string SlaSelect = """
        SELECT id, name, category, priority, response_time_hours, resolution_time_hours, is_active, tenant_id,
            COALESCE(created_id, ''), created_date
        FROM engagement_sla_policies
        """;

    private readonly IDatabaseConnectionFactory _factory;

    public EngagementRepository(IDatabaseConnectionFactory factory) => _factory = factory;

    // ==================== SURVEYS ====================
    public async Task<List<SurveyTemplate>> ListSurveysAsync(string tenantId, bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        var list = new List<SurveyTemplate>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        var sql = SurveySelect + " WHERE tenant_id = @p1 AND deleted_at IS NULL";
        if (!includeInactive) sql += " AND status <> 'archived'";
        sql += " ORDER BY created_date DESC";
        command.CommandText = sql;
        command.Parameters.Add(new NpgsqlParameter("p1", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            list.Add(ReadSurvey(reader));
        return list;
    }

    public async Task<SurveyTemplate?> GetSurveyAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = SurveySelect + " WHERE id = @p1 AND tenant_id = @p2 AND deleted_at IS NULL";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadSurvey(reader) : null;
    }

    public async Task<SurveyTemplate> CreateSurveyAsync(SurveyTemplate survey, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(survey.TenantId);
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        var newId = Guid.NewGuid().ToString();

        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO engagement_surveys (id, code, title, description, survey_type, status, is_anonymous,
                allow_multiple_responses, start_date, end_date, target_audience, tenant_id, created_id, updated_id,
                created_date, updated_date, created_at, updated_at)
            VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12, $13, $13, $14, $14, $15, $15)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(newId)));
        command.Parameters.Add(new NpgsqlParameter("p2", survey.Code));
        command.Parameters.Add(new NpgsqlParameter("p3", survey.Title));
        command.Parameters.Add(new NpgsqlParameter("p4", survey.Description));
        command.Parameters.Add(new NpgsqlParameter("p5", survey.SurveyType));
        command.Parameters.Add(new NpgsqlParameter("p6", survey.Status));
        command.Parameters.Add(new NpgsqlParameter("p7", survey.IsAnonymous));
        command.Parameters.Add(new NpgsqlParameter("p8", survey.AllowMultipleResponses));
        command.Parameters.Add(new NpgsqlParameter("p9", string.IsNullOrEmpty(survey.StartDate) ? (object)DBNull.Value : DateTimeOffset.Parse(survey.StartDate)));
        command.Parameters.Add(new NpgsqlParameter("p10", string.IsNullOrEmpty(survey.EndDate) ? (object)DBNull.Value : DateTimeOffset.Parse(survey.EndDate)));
        command.Parameters.Add(new NpgsqlParameter("p11", survey.TargetAudienceJson));
        command.Parameters.Add(new NpgsqlParameter("p12", tenantId));
        command.Parameters.Add(new NpgsqlParameter("p13", actorId));
        command.Parameters.Add(new NpgsqlParameter("p14", now));
        command.Parameters.Add(new NpgsqlParameter("p15", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);

        survey.Id = newId;
        survey.TenantId = tenantId;
        survey.CreatedId = actorId;
        survey.UpdatedId = actorId;
        survey.CreatedDate = nowText;
        survey.UpdatedDate = nowText;
        survey.CreatedAt = nowText;
        survey.UpdatedAt = nowText;
        return survey;
    }

    public async Task<SurveyTemplate> UpdateSurveyAsync(SurveyTemplate survey, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(survey.TenantId);
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);

        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE engagement_surveys SET code = $2, title = $3, description = $4, survey_type = $5, status = $6,
                is_anonymous = $7, allow_multiple_responses = $8, start_date = $9, end_date = $10,
                target_audience = $11, updated_id = $12, updated_date = $13, updated_at = $13
            WHERE id = $1 AND tenant_id = $14 AND deleted_at IS NULL
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(survey.Id)));
        command.Parameters.Add(new NpgsqlParameter("p2", survey.Code));
        command.Parameters.Add(new NpgsqlParameter("p3", survey.Title));
        command.Parameters.Add(new NpgsqlParameter("p4", survey.Description));
        command.Parameters.Add(new NpgsqlParameter("p5", survey.SurveyType));
        command.Parameters.Add(new NpgsqlParameter("p6", survey.Status));
        command.Parameters.Add(new NpgsqlParameter("p7", survey.IsAnonymous));
        command.Parameters.Add(new NpgsqlParameter("p8", survey.AllowMultipleResponses));
        command.Parameters.Add(new NpgsqlParameter("p9", string.IsNullOrEmpty(survey.StartDate) ? (object)DBNull.Value : DateTimeOffset.Parse(survey.StartDate)));
        command.Parameters.Add(new NpgsqlParameter("p10", string.IsNullOrEmpty(survey.EndDate) ? (object)DBNull.Value : DateTimeOffset.Parse(survey.EndDate)));
        command.Parameters.Add(new NpgsqlParameter("p11", survey.TargetAudienceJson));
        command.Parameters.Add(new NpgsqlParameter("p12", actorId));
        command.Parameters.Add(new NpgsqlParameter("p13", now));
        command.Parameters.Add(new NpgsqlParameter("p14", tenantId));
        await command.ExecuteNonQueryAsync(cancellationToken);

        survey.TenantId = tenantId;
        survey.UpdatedId = actorId;
        survey.UpdatedDate = nowText;
        survey.UpdatedAt = nowText;
        return survey;
    }

    public async Task SoftDeleteSurveyAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return;
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE engagement_surveys SET deleted_at = $2, updated_id = $3, updated_date = $4, updated_at = $4
            WHERE id = $1 AND tenant_id = $5 AND deleted_at IS NULL
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", now));
        command.Parameters.Add(new NpgsqlParameter("p3", actorId));
        command.Parameters.Add(new NpgsqlParameter("p4", now));
        command.Parameters.Add(new NpgsqlParameter("p5", TenantContext.TenantOrDefault(tenantId)));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    // ==================== SURVEY SECTIONS ====================
    public async Task<List<SurveySection>> ListSurveySectionsAsync(string surveyId, string tenantId, CancellationToken cancellationToken = default)
    {
        var list = new List<SurveySection>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = SectionSelect + " WHERE survey_id = @p1 AND tenant_id = @p2 ORDER BY sort_order ASC, created_date ASC";
        command.Parameters.Add(new NpgsqlParameter("p1", surveyId));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            list.Add(ReadSection(reader));
        return list;
    }

    public async Task<SurveySection?> GetSurveySectionAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = SectionSelect + " WHERE id = @p1 AND tenant_id = @p2";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadSection(reader) : null;
    }

    public async Task<SurveySection> CreateSurveySectionAsync(SurveySection section, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(section.TenantId);
        var nowText = TimeFmt.NowRfc3339();
        var newId = Guid.NewGuid().ToString();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO engagement_survey_sections (id, survey_id, title, description, sort_order, is_required,
                tenant_id, created_id, created_date)
            VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(newId)));
        command.Parameters.Add(new NpgsqlParameter("p2", section.SurveyId));
        command.Parameters.Add(new NpgsqlParameter("p3", section.Title));
        command.Parameters.Add(new NpgsqlParameter("p4", section.Description));
        command.Parameters.Add(new NpgsqlParameter("p5", section.SortOrder));
        command.Parameters.Add(new NpgsqlParameter("p6", section.IsRequired));
        command.Parameters.Add(new NpgsqlParameter("p7", tenantId));
        command.Parameters.Add(new NpgsqlParameter("p8", actorId));
        command.Parameters.Add(new NpgsqlParameter("p9", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);
        section.Id = newId;
        section.TenantId = tenantId;
        section.CreatedId = actorId;
        section.CreatedDate = nowText;
        return section;
    }

    public async Task<SurveySection> UpdateSurveySectionAsync(SurveySection section, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(section.TenantId);
        var nowText = TimeFmt.NowRfc3339();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE engagement_survey_sections SET title = $2, description = $3, sort_order = $4, is_required = $5
            WHERE id = $1 AND tenant_id = $6
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(section.Id)));
        command.Parameters.Add(new NpgsqlParameter("p2", section.Title));
        command.Parameters.Add(new NpgsqlParameter("p3", section.Description));
        command.Parameters.Add(new NpgsqlParameter("p4", section.SortOrder));
        command.Parameters.Add(new NpgsqlParameter("p5", section.IsRequired));
        command.Parameters.Add(new NpgsqlParameter("p6", tenantId));
        await command.ExecuteNonQueryAsync(cancellationToken);
        section.TenantId = tenantId;
        return section;
    }

    public async Task DeleteSurveySectionAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM engagement_survey_sections WHERE id = @p1 AND tenant_id = @p2";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    // ==================== SURVEY QUESTIONS ====================
    public async Task<List<SurveyQuestion>> ListSurveyQuestionsAsync(string sectionId, string tenantId, CancellationToken cancellationToken = default)
    {
        var list = new List<SurveyQuestion>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = QuestionSelect + " WHERE section_id = @p1 AND tenant_id = @p2 ORDER BY sort_order ASC, created_date ASC";
        command.Parameters.Add(new NpgsqlParameter("p1", sectionId));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            list.Add(ReadQuestion(reader));
        return list;
    }

    public async Task<SurveyQuestion?> GetSurveyQuestionAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = QuestionSelect + " WHERE id = @p1 AND tenant_id = @p2";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadQuestion(reader) : null;
    }

    public async Task<SurveyQuestion> CreateSurveyQuestionAsync(SurveyQuestion question, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(question.TenantId);
        var nowText = TimeFmt.NowRfc3339();
        var newId = Guid.NewGuid().ToString();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO engagement_survey_questions (id, section_id, title, description, question_type, options,
                is_required, min_value, max_value, sort_order, weight, tenant_id, created_id, created_date)
            VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12, $13, $14)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(newId)));
        command.Parameters.Add(new NpgsqlParameter("p2", question.SectionId));
        command.Parameters.Add(new NpgsqlParameter("p3", question.Title));
        command.Parameters.Add(new NpgsqlParameter("p4", question.Description));
        command.Parameters.Add(new NpgsqlParameter("p5", question.QuestionType));
        command.Parameters.Add(new NpgsqlParameter("p6", question.OptionsJson));
        command.Parameters.Add(new NpgsqlParameter("p7", question.IsRequired));
        command.Parameters.Add(new NpgsqlParameter("p8", question.MinValue is null ? (object)DBNull.Value : question.MinValue.Value));
        command.Parameters.Add(new NpgsqlParameter("p9", question.MaxValue is null ? (object)DBNull.Value : question.MaxValue.Value));
        command.Parameters.Add(new NpgsqlParameter("p10", question.SortOrder));
        command.Parameters.Add(new NpgsqlParameter("p11", question.Weight));
        command.Parameters.Add(new NpgsqlParameter("p12", tenantId));
        command.Parameters.Add(new NpgsqlParameter("p13", actorId));
        command.Parameters.Add(new NpgsqlParameter("p14", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);
        question.Id = newId;
        question.TenantId = tenantId;
        question.CreatedId = actorId;
        question.CreatedDate = nowText;
        return question;
    }

    public async Task<SurveyQuestion> UpdateSurveyQuestionAsync(SurveyQuestion question, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(question.TenantId);
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE engagement_survey_questions SET title = $2, description = $3, question_type = $4, options = $5,
                is_required = $6, min_value = $7, max_value = $8, sort_order = $9, weight = $10
            WHERE id = $1 AND tenant_id = $11
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(question.Id)));
        command.Parameters.Add(new NpgsqlParameter("p2", question.Title));
        command.Parameters.Add(new NpgsqlParameter("p3", question.Description));
        command.Parameters.Add(new NpgsqlParameter("p4", question.QuestionType));
        command.Parameters.Add(new NpgsqlParameter("p5", question.OptionsJson));
        command.Parameters.Add(new NpgsqlParameter("p6", question.IsRequired));
        command.Parameters.Add(new NpgsqlParameter("p7", question.MinValue is null ? (object)DBNull.Value : question.MinValue.Value));
        command.Parameters.Add(new NpgsqlParameter("p8", question.MaxValue is null ? (object)DBNull.Value : question.MaxValue.Value));
        command.Parameters.Add(new NpgsqlParameter("p9", question.SortOrder));
        command.Parameters.Add(new NpgsqlParameter("p10", question.Weight));
        command.Parameters.Add(new NpgsqlParameter("p11", tenantId));
        await command.ExecuteNonQueryAsync(cancellationToken);
        question.TenantId = tenantId;
        return question;
    }

    public async Task DeleteSurveyQuestionAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM engagement_survey_questions WHERE id = @p1 AND tenant_id = @p2";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    // ==================== SURVEY RESPONSES ====================
    public async Task<List<SurveyResponse>> ListSurveyResponsesAsync(string surveyId, string? respondentId = null, string? status = null, CancellationToken cancellationToken = default)
    {
        var list = new List<SurveyResponse>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        var sql = ResponseSelect + " WHERE survey_id = @p1";
        var paramIndex = 2;
        if (!string.IsNullOrEmpty(respondentId)) { sql += $" AND respondent_id = @p{paramIndex++}"; command.Parameters.Add(new NpgsqlParameter($"p{paramIndex - 1}", respondentId)); }
        if (!string.IsNullOrEmpty(status)) { sql += $" AND status = @p{paramIndex++}"; command.Parameters.Add(new NpgsqlParameter($"p{paramIndex - 1}", status)); }
        sql += " ORDER BY created_date DESC";
        command.CommandText = sql;
        command.Parameters.Add(new NpgsqlParameter("p1", surveyId));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            list.Add(ReadResponse(reader));
        return list;
    }

    public async Task<SurveyResponse?> GetSurveyResponseAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = ResponseSelect + " WHERE id = @p1 AND tenant_id = @p2";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadResponse(reader) : null;
    }

    public async Task<SurveyResponse> CreateSurveyResponseAsync(SurveyResponse response, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(response.TenantId);
        var nowText = TimeFmt.NowRfc3339();
        var newId = Guid.NewGuid().ToString();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO engagement_survey_responses (id, survey_id, respondent_id, respondent_name, status,
                submitted_at, tenant_id, created_id, created_date, updated_at)
            VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $9)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(newId)));
        command.Parameters.Add(new NpgsqlParameter("p2", response.SurveyId));
        command.Parameters.Add(new NpgsqlParameter("p3", response.RespondentId is null ? (object)DBNull.Value : response.RespondentId));
        command.Parameters.Add(new NpgsqlParameter("p4", response.RespondentName));
        command.Parameters.Add(new NpgsqlParameter("p5", response.Status));
        command.Parameters.Add(new NpgsqlParameter("p6", string.IsNullOrEmpty(response.SubmittedAt) ? (object)DBNull.Value : DateTimeOffset.Parse(response.SubmittedAt)));
        command.Parameters.Add(new NpgsqlParameter("p7", tenantId));
        command.Parameters.Add(new NpgsqlParameter("p8", actorId));
        command.Parameters.Add(new NpgsqlParameter("p9", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);
        response.Id = newId;
        response.TenantId = tenantId;
        response.CreatedId = actorId;
        response.CreatedDate = nowText;
        response.UpdatedAt = nowText;
        return response;
    }

    public async Task<SurveyResponse> UpdateSurveyResponseAsync(SurveyResponse response, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(response.TenantId);
        var nowText = TimeFmt.NowRfc3339();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE engagement_survey_responses SET respondent_name = $2, status = $3, submitted_at = $4,
                updated_at = $5 WHERE id = $1 AND tenant_id = $6
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(response.Id)));
        command.Parameters.Add(new NpgsqlParameter("p2", response.RespondentName));
        command.Parameters.Add(new NpgsqlParameter("p3", response.Status));
        command.Parameters.Add(new NpgsqlParameter("p4", string.IsNullOrEmpty(response.SubmittedAt) ? (object)DBNull.Value : DateTimeOffset.Parse(response.SubmittedAt)));
        command.Parameters.Add(new NpgsqlParameter("p5", nowText));
        command.Parameters.Add(new NpgsqlParameter("p6", tenantId));
        await command.ExecuteNonQueryAsync(cancellationToken);
        response.TenantId = tenantId;
        response.UpdatedAt = nowText;
        return response;
    }

    // ==================== SURVEY ANSWERS ====================
    public async Task<List<SurveyAnswer>> ListSurveyAnswersAsync(string responseId, string tenantId, CancellationToken cancellationToken = default)
    {
        var list = new List<SurveyAnswer>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = AnswerSelect + " WHERE response_id = @p1 AND tenant_id = @p2 ORDER BY created_date ASC";
        command.Parameters.Add(new NpgsqlParameter("p1", responseId));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            list.Add(ReadAnswer(reader));
        return list;
    }

    public async Task<SurveyAnswer> CreateSurveyAnswerAsync(SurveyAnswer answer, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(answer.TenantId);
        var nowText = TimeFmt.NowRfc3339();
        var newId = Guid.NewGuid().ToString();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO engagement_survey_answers (id, response_id, question_id, answer_text, answer_value,
                selected_option_ids, tenant_id, created_id, created_date)
            VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(newId)));
        command.Parameters.Add(new NpgsqlParameter("p2", answer.ResponseId));
        command.Parameters.Add(new NpgsqlParameter("p3", answer.QuestionId));
        command.Parameters.Add(new NpgsqlParameter("p4", answer.AnswerText));
        command.Parameters.Add(new NpgsqlParameter("p5", answer.AnswerValue is null ? (object)DBNull.Value : answer.AnswerValue.Value));
        command.Parameters.Add(new NpgsqlParameter("p6", answer.SelectedOptionIdsJson));
        command.Parameters.Add(new NpgsqlParameter("p7", tenantId));
        command.Parameters.Add(new NpgsqlParameter("p8", actorId));
        command.Parameters.Add(new NpgsqlParameter("p9", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);
        answer.Id = newId;
        answer.TenantId = tenantId;
        answer.CreatedId = actorId;
        answer.CreatedDate = nowText;
        return answer;
    }

    // ==================== POLLS ====================
    public async Task<List<Poll>> ListPollsAsync(string tenantId, bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        var list = new List<Poll>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        var sql = PollSelect + " WHERE tenant_id = @p1 AND deleted_at IS NULL";
        if (!includeInactive) sql += " AND status <> 'archived'";
        sql += " ORDER BY created_date DESC";
        command.CommandText = sql;
        command.Parameters.Add(new NpgsqlParameter("p1", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            list.Add(ReadPoll(reader));
        return list;
    }

    public async Task<Poll?> GetPollAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = PollSelect + " WHERE id = @p1 AND tenant_id = @p2 AND deleted_at IS NULL";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadPoll(reader) : null;
    }

    public async Task<Poll> CreatePollAsync(Poll poll, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(poll.TenantId);
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        var newId = Guid.NewGuid().ToString();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO engagement_polls (id, code, title, description, poll_type, status, start_date, end_date,
                allow_anonymous, allow_vote_change, max_votes_per_user, target_audience, tenant_id, created_id,
                updated_id, created_date, updated_date, created_at, updated_at)
            VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12, $13, $13, $14, $14, $15, $15)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(newId)));
        command.Parameters.Add(new NpgsqlParameter("p2", poll.Code));
        command.Parameters.Add(new NpgsqlParameter("p3", poll.Title));
        command.Parameters.Add(new NpgsqlParameter("p4", poll.Description));
        command.Parameters.Add(new NpgsqlParameter("p5", poll.PollType));
        command.Parameters.Add(new NpgsqlParameter("p6", poll.Status));
        command.Parameters.Add(new NpgsqlParameter("p7", string.IsNullOrEmpty(poll.StartDate) ? (object)DBNull.Value : DateTimeOffset.Parse(poll.StartDate)));
        command.Parameters.Add(new NpgsqlParameter("p8", string.IsNullOrEmpty(poll.EndDate) ? (object)DBNull.Value : DateTimeOffset.Parse(poll.EndDate)));
        command.Parameters.Add(new NpgsqlParameter("p9", poll.AllowAnonymous));
        command.Parameters.Add(new NpgsqlParameter("p10", poll.AllowVoteChange));
        command.Parameters.Add(new NpgsqlParameter("p11", poll.MaxVotesPerUser));
        command.Parameters.Add(new NpgsqlParameter("p12", poll.TargetAudienceJson));
        command.Parameters.Add(new NpgsqlParameter("p13", tenantId));
        command.Parameters.Add(new NpgsqlParameter("p14", actorId));
        command.Parameters.Add(new NpgsqlParameter("p15", now));
        command.Parameters.Add(new NpgsqlParameter("p16", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);
        poll.Id = newId;
        poll.TenantId = tenantId;
        poll.CreatedId = actorId;
        poll.UpdatedId = actorId;
        poll.CreatedDate = nowText;
        poll.UpdatedDate = nowText;
        poll.CreatedAt = nowText;
        poll.UpdatedAt = nowText;
        return poll;
    }

    public async Task<Poll> UpdatePollAsync(Poll poll, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(poll.TenantId);
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE engagement_polls SET code = $2, title = $3, description = $4, poll_type = $5, status = $6,
                start_date = $7, end_date = $8, allow_anonymous = $9, allow_vote_change = $10,
                max_votes_per_user = $11, target_audience = $12, updated_id = $13, updated_date = $14, updated_at = $14
            WHERE id = $1 AND tenant_id = $15 AND deleted_at IS NULL
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(poll.Id)));
        command.Parameters.Add(new NpgsqlParameter("p2", poll.Code));
        command.Parameters.Add(new NpgsqlParameter("p3", poll.Title));
        command.Parameters.Add(new NpgsqlParameter("p4", poll.Description));
        command.Parameters.Add(new NpgsqlParameter("p5", poll.PollType));
        command.Parameters.Add(new NpgsqlParameter("p6", poll.Status));
        command.Parameters.Add(new NpgsqlParameter("p7", string.IsNullOrEmpty(poll.StartDate) ? (object)DBNull.Value : DateTimeOffset.Parse(poll.StartDate)));
        command.Parameters.Add(new NpgsqlParameter("p8", string.IsNullOrEmpty(poll.EndDate) ? (object)DBNull.Value : DateTimeOffset.Parse(poll.EndDate)));
        command.Parameters.Add(new NpgsqlParameter("p9", poll.AllowAnonymous));
        command.Parameters.Add(new NpgsqlParameter("p10", poll.AllowVoteChange));
        command.Parameters.Add(new NpgsqlParameter("p11", poll.MaxVotesPerUser));
        command.Parameters.Add(new NpgsqlParameter("p12", poll.TargetAudienceJson));
        command.Parameters.Add(new NpgsqlParameter("p13", actorId));
        command.Parameters.Add(new NpgsqlParameter("p14", now));
        command.Parameters.Add(new NpgsqlParameter("p15", tenantId));
        await command.ExecuteNonQueryAsync(cancellationToken);
        poll.TenantId = tenantId;
        poll.UpdatedId = actorId;
        poll.UpdatedDate = nowText;
        poll.UpdatedAt = nowText;
        return poll;
    }

    public async Task SoftDeletePollAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return;
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE engagement_polls SET deleted_at = $2, updated_id = $3, updated_date = $4, updated_at = $4
            WHERE id = $1 AND tenant_id = $5 AND deleted_at IS NULL
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", now));
        command.Parameters.Add(new NpgsqlParameter("p3", actorId));
        command.Parameters.Add(new NpgsqlParameter("p4", now));
        command.Parameters.Add(new NpgsqlParameter("p5", TenantContext.TenantOrDefault(tenantId)));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    // ==================== POLL OPTIONS ====================
    public async Task<List<PollOption>> ListPollOptionsAsync(string pollId, string tenantId, CancellationToken cancellationToken = default)
    {
        var list = new List<PollOption>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = OptionSelect + " WHERE poll_id = @p1 AND tenant_id = @p2 ORDER BY sort_order ASC, created_date ASC";
        command.Parameters.Add(new NpgsqlParameter("p1", pollId));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            list.Add(ReadOption(reader));
        return list;
    }

    public async Task<PollOption?> GetPollOptionAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = OptionSelect + " WHERE id = @p1 AND tenant_id = @p2";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadOption(reader) : null;
    }

    public async Task<PollOption> CreatePollOptionAsync(PollOption option, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(option.TenantId);
        var nowText = TimeFmt.NowRfc3339();
        var newId = Guid.NewGuid().ToString();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO engagement_poll_options (id, poll_id, title, description, sort_order, color,
                tenant_id, created_id, created_date)
            VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(newId)));
        command.Parameters.Add(new NpgsqlParameter("p2", option.PollId));
        command.Parameters.Add(new NpgsqlParameter("p3", option.Title));
        command.Parameters.Add(new NpgsqlParameter("p4", option.Description));
        command.Parameters.Add(new NpgsqlParameter("p5", option.SortOrder));
        command.Parameters.Add(new NpgsqlParameter("p6", option.Color));
        command.Parameters.Add(new NpgsqlParameter("p7", tenantId));
        command.Parameters.Add(new NpgsqlParameter("p8", actorId));
        command.Parameters.Add(new NpgsqlParameter("p9", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);
        option.Id = newId;
        option.TenantId = tenantId;
        option.CreatedId = actorId;
        option.CreatedDate = nowText;
        return option;
    }

    public async Task<PollOption> UpdatePollOptionAsync(PollOption option, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(option.TenantId);
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE engagement_poll_options SET title = $2, description = $3, sort_order = $4, color = $5
            WHERE id = $1 AND tenant_id = $6
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(option.Id)));
        command.Parameters.Add(new NpgsqlParameter("p2", option.Title));
        command.Parameters.Add(new NpgsqlParameter("p3", option.Description));
        command.Parameters.Add(new NpgsqlParameter("p4", option.SortOrder));
        command.Parameters.Add(new NpgsqlParameter("p5", option.Color));
        command.Parameters.Add(new NpgsqlParameter("p6", tenantId));
        await command.ExecuteNonQueryAsync(cancellationToken);
        option.TenantId = tenantId;
        return option;
    }

    public async Task DeletePollOptionAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM engagement_poll_options WHERE id = @p1 AND tenant_id = @p2";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    // ==================== POLL VOTES ====================
    public async Task<List<PollVote>> ListPollVotesAsync(string pollId, string? voterId = null, CancellationToken cancellationToken = default)
    {
        var list = new List<PollVote>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        var sql = VoteSelect + " WHERE poll_id = @p1";
        if (!string.IsNullOrEmpty(voterId)) { sql += " AND voter_id = @p2"; command.Parameters.Add(new NpgsqlParameter("p2", voterId)); }
        sql += " ORDER BY created_at DESC";
        command.CommandText = sql;
        command.Parameters.Add(new NpgsqlParameter("p1", pollId));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            list.Add(ReadVote(reader));
        return list;
    }

    public async Task<PollVote?> GetPollVoteAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = VoteSelect + " WHERE id = @p1 AND tenant_id = @p2";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadVote(reader) : null;
    }

    public async Task<PollVote> CreatePollVoteAsync(PollVote vote, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(vote.TenantId);
        var nowText = TimeFmt.NowRfc3339();
        var newId = Guid.NewGuid().ToString();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO engagement_poll_votes (id, poll_id, option_id, voter_id, voter_ip, tenant_id, created_at)
            VALUES ($1, $2, $3, $4, $5, $6, $7)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(newId)));
        command.Parameters.Add(new NpgsqlParameter("p2", vote.PollId));
        command.Parameters.Add(new NpgsqlParameter("p3", vote.OptionId));
        command.Parameters.Add(new NpgsqlParameter("p4", vote.VoterId is null ? (object)DBNull.Value : vote.VoterId));
        command.Parameters.Add(new NpgsqlParameter("p5", vote.VoterIp));
        command.Parameters.Add(new NpgsqlParameter("p6", tenantId));
        command.Parameters.Add(new NpgsqlParameter("p7", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);
        vote.Id = newId;
        vote.TenantId = tenantId;
        vote.CreatedAt = nowText;
        return vote;
    }

    public async Task<PollVote?> GetExistingVoteAsync(string pollId, string voterId, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = VoteSelect + " WHERE poll_id = @p1 AND voter_id = @p2 ORDER BY created_at DESC LIMIT 1";
        command.Parameters.Add(new NpgsqlParameter("p1", pollId));
        command.Parameters.Add(new NpgsqlParameter("p2", voterId));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadVote(reader) : null;
    }

    // ==================== REWARDS ====================
    public async Task<List<RewardCatalog>> ListRewardsAsync(string tenantId, bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        var list = new List<RewardCatalog>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        var sql = RewardSelect + " WHERE tenant_id = @p1 AND deleted_at IS NULL";
        if (!includeInactive) sql += " AND is_active = true";
        sql += " ORDER BY created_date DESC";
        command.CommandText = sql;
        command.Parameters.Add(new NpgsqlParameter("p1", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            list.Add(ReadReward(reader));
        return list;
    }

    public async Task<RewardCatalog?> GetRewardAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = RewardSelect + " WHERE id = @p1 AND tenant_id = @p2 AND deleted_at IS NULL";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadReward(reader) : null;
    }

    public async Task<RewardCatalog> CreateRewardAsync(RewardCatalog reward, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(reward.TenantId);
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        var newId = Guid.NewGuid().ToString();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO engagement_rewards (id, code, title, description, category, cost_points, stock_quantity,
                is_active, start_date, end_date, image_url, terms, tenant_id, created_id, updated_id, created_date,
                updated_date, created_at, updated_at)
            VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12, $13, $14, $14, $15, $15, $16, $16)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(newId)));
        command.Parameters.Add(new NpgsqlParameter("p2", reward.Code));
        command.Parameters.Add(new NpgsqlParameter("p3", reward.Title));
        command.Parameters.Add(new NpgsqlParameter("p4", reward.Description));
        command.Parameters.Add(new NpgsqlParameter("p5", reward.Category));
        command.Parameters.Add(new NpgsqlParameter("p6", reward.CostPoints));
        command.Parameters.Add(new NpgsqlParameter("p7", reward.StockQuantity));
        command.Parameters.Add(new NpgsqlParameter("p8", reward.IsActive));
        command.Parameters.Add(new NpgsqlParameter("p9", string.IsNullOrEmpty(reward.StartDate) ? (object)DBNull.Value : DateTimeOffset.Parse(reward.StartDate)));
        command.Parameters.Add(new NpgsqlParameter("p10", string.IsNullOrEmpty(reward.EndDate) ? (object)DBNull.Value : DateTimeOffset.Parse(reward.EndDate)));
        command.Parameters.Add(new NpgsqlParameter("p11", reward.ImageUrl));
        command.Parameters.Add(new NpgsqlParameter("p12", reward.Terms));
        command.Parameters.Add(new NpgsqlParameter("p13", tenantId));
        command.Parameters.Add(new NpgsqlParameter("p14", actorId));
        command.Parameters.Add(new NpgsqlParameter("p15", now));
        command.Parameters.Add(new NpgsqlParameter("p16", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);
        reward.Id = newId;
        reward.TenantId = tenantId;
        reward.CreatedId = actorId;
        reward.UpdatedId = actorId;
        reward.CreatedDate = nowText;
        reward.UpdatedDate = nowText;
        reward.CreatedAt = nowText;
        reward.UpdatedAt = nowText;
        return reward;
    }

    public async Task<RewardCatalog> UpdateRewardAsync(RewardCatalog reward, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(reward.TenantId);
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE engagement_rewards SET code = $2, title = $3, description = $4, category = $5, cost_points = $6,
                stock_quantity = $7, is_active = $8, start_date = $9, end_date = $10, image_url = $11, terms = $12,
                updated_id = $13, updated_date = $14, updated_at = $14
            WHERE id = $1 AND tenant_id = $15 AND deleted_at IS NULL
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(reward.Id)));
        command.Parameters.Add(new NpgsqlParameter("p2", reward.Code));
        command.Parameters.Add(new NpgsqlParameter("p3", reward.Title));
        command.Parameters.Add(new NpgsqlParameter("p4", reward.Description));
        command.Parameters.Add(new NpgsqlParameter("p5", reward.Category));
        command.Parameters.Add(new NpgsqlParameter("p6", reward.CostPoints));
        command.Parameters.Add(new NpgsqlParameter("p7", reward.StockQuantity));
        command.Parameters.Add(new NpgsqlParameter("p8", reward.IsActive));
        command.Parameters.Add(new NpgsqlParameter("p9", string.IsNullOrEmpty(reward.StartDate) ? (object)DBNull.Value : DateTimeOffset.Parse(reward.StartDate)));
        command.Parameters.Add(new NpgsqlParameter("p10", string.IsNullOrEmpty(reward.EndDate) ? (object)DBNull.Value : DateTimeOffset.Parse(reward.EndDate)));
        command.Parameters.Add(new NpgsqlParameter("p11", reward.ImageUrl));
        command.Parameters.Add(new NpgsqlParameter("p12", reward.Terms));
        command.Parameters.Add(new NpgsqlParameter("p13", actorId));
        command.Parameters.Add(new NpgsqlParameter("p14", now));
        command.Parameters.Add(new NpgsqlParameter("p15", tenantId));
        await command.ExecuteNonQueryAsync(cancellationToken);
        reward.TenantId = tenantId;
        reward.UpdatedId = actorId;
        reward.UpdatedDate = nowText;
        reward.UpdatedAt = nowText;
        return reward;
    }

    public async Task SoftDeleteRewardAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return;
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE engagement_rewards SET deleted_at = $2, updated_id = $3, updated_date = $4, updated_at = $4
            WHERE id = $1 AND tenant_id = $5 AND deleted_at IS NULL
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", now));
        command.Parameters.Add(new NpgsqlParameter("p3", actorId));
        command.Parameters.Add(new NpgsqlParameter("p4", now));
        command.Parameters.Add(new NpgsqlParameter("p5", TenantContext.TenantOrDefault(tenantId)));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    // ==================== RECOGNITIONS ====================
    public async Task<List<Recognition>> ListRecognitionsAsync(string tenantId, string? fromUserId = null, string? toUserId = null, CancellationToken cancellationToken = default)
    {
        var list = new List<Recognition>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        var sql = RecognitionSelect + " WHERE tenant_id = @p1";
        var paramIndex = 2;
        if (!string.IsNullOrEmpty(fromUserId)) { sql += $" AND from_user_id = @p{paramIndex++}"; command.Parameters.Add(new NpgsqlParameter($"p{paramIndex - 1}", fromUserId)); }
        if (!string.IsNullOrEmpty(toUserId)) { sql += $" AND to_user_id = @p{paramIndex++}"; command.Parameters.Add(new NpgsqlParameter($"p{paramIndex - 1}", toUserId)); }
        sql += " ORDER BY created_date DESC";
        command.CommandText = sql;
        command.Parameters.Add(new NpgsqlParameter("p1", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            list.Add(ReadRecognition(reader));
        return list;
    }

    public async Task<Recognition?> GetRecognitionAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = RecognitionSelect + " WHERE id = @p1 AND tenant_id = @p2";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadRecognition(reader) : null;
    }

    public async Task<Recognition> CreateRecognitionAsync(Recognition recognition, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(recognition.TenantId);
        var nowText = TimeFmt.NowRfc3339();
        var newId = Guid.NewGuid().ToString();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO engagement_recognitions (id, code, title, message, recognition_type, from_user_id,
                from_user_name, to_user_id, to_user_name, points_awarded, badge_id, visibility, status,
                tenant_id, created_id, created_date)
            VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12, $13, $14, $15, $16)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(newId)));
        command.Parameters.Add(new NpgsqlParameter("p2", recognition.Code));
        command.Parameters.Add(new NpgsqlParameter("p3", recognition.Title));
        command.Parameters.Add(new NpgsqlParameter("p4", recognition.Message));
        command.Parameters.Add(new NpgsqlParameter("p5", recognition.RecognitionType));
        command.Parameters.Add(new NpgsqlParameter("p6", recognition.FromUserId));
        command.Parameters.Add(new NpgsqlParameter("p7", recognition.FromUserName));
        command.Parameters.Add(new NpgsqlParameter("p8", recognition.ToUserId));
        command.Parameters.Add(new NpgsqlParameter("p9", recognition.ToUserName));
        command.Parameters.Add(new NpgsqlParameter("p10", recognition.PointsAwarded));
        command.Parameters.Add(new NpgsqlParameter("p11", recognition.BadgeId is null ? (object)DBNull.Value : recognition.BadgeId));
        command.Parameters.Add(new NpgsqlParameter("p12", recognition.Visibility));
        command.Parameters.Add(new NpgsqlParameter("p13", recognition.Status));
        command.Parameters.Add(new NpgsqlParameter("p14", tenantId));
        command.Parameters.Add(new NpgsqlParameter("p15", actorId));
        command.Parameters.Add(new NpgsqlParameter("p16", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);
        recognition.Id = newId;
        recognition.TenantId = tenantId;
        recognition.CreatedId = actorId;
        recognition.CreatedDate = nowText;
        return recognition;
    }

    // ==================== USER POINTS ====================
    public async Task<UserPoints?> GetUserPointsAsync(string userId, string tenantId, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = UserPointsSelect + " WHERE user_id = @p1 AND tenant_id = @p2";
        command.Parameters.Add(new NpgsqlParameter("p1", userId));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadUserPoints(reader) : null;
    }

    public async Task<UserPoints> UpsertUserPointsAsync(UserPoints points, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(points.TenantId);
        var nowText = TimeFmt.NowRfc3339();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO engagement_user_points (id, user_id, tenant_id, total_points, available_points, lifetime_earned, last_updated)
            VALUES ($1, $2, $3, $4, $5, $6, $7)
            ON CONFLICT (user_id, tenant_id) DO UPDATE SET total_points = $4, available_points = $5,
                lifetime_earned = $6, last_updated = $7
            RETURNING id
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", points.Id.Length > 0 && Guid.TryParse(points.Id, out var pid) ? pid : Guid.NewGuid()));
        command.Parameters.Add(new NpgsqlParameter("p2", points.UserId));
        command.Parameters.Add(new NpgsqlParameter("p3", tenantId));
        command.Parameters.Add(new NpgsqlParameter("p4", points.TotalPoints));
        command.Parameters.Add(new NpgsqlParameter("p5", points.AvailablePoints));
        command.Parameters.Add(new NpgsqlParameter("p6", points.LifetimeEarned));
        command.Parameters.Add(new NpgsqlParameter("p7", nowText));
        var id = await command.ExecuteScalarAsync(cancellationToken);
        points.Id = id?.ToString() ?? Guid.NewGuid().ToString();
        points.TenantId = tenantId;
        points.LastUpdated = nowText;
        return points;
    }

    public async Task<List<PointsTransaction>> ListPointsTransactionsAsync(string userId, string tenantId, CancellationToken cancellationToken = default)
    {
        var list = new List<PointsTransaction>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = PointsTxSelect + " WHERE user_id = @p1 AND tenant_id = @p2 ORDER BY created_at DESC";
        command.Parameters.Add(new NpgsqlParameter("p1", userId));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            list.Add(ReadPointsTx(reader));
        return list;
    }

    public async Task<PointsTransaction> CreatePointsTransactionAsync(PointsTransaction tx, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(tx.TenantId);
        var nowText = TimeFmt.NowRfc3339();
        var newId = Guid.NewGuid().ToString();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO engagement_points_transactions (id, user_id, type, amount, reference_type, reference_id,
                description, balance_after, tenant_id, created_id, created_at)
            VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(newId)));
        command.Parameters.Add(new NpgsqlParameter("p2", tx.UserId));
        command.Parameters.Add(new NpgsqlParameter("p3", tx.Type));
        command.Parameters.Add(new NpgsqlParameter("p4", tx.Amount));
        command.Parameters.Add(new NpgsqlParameter("p5", tx.ReferenceType));
        command.Parameters.Add(new NpgsqlParameter("p6", tx.ReferenceId));
        command.Parameters.Add(new NpgsqlParameter("p7", tx.Description));
        command.Parameters.Add(new NpgsqlParameter("p8", tx.BalanceAfter));
        command.Parameters.Add(new NpgsqlParameter("p9", tenantId));
        command.Parameters.Add(new NpgsqlParameter("p10", actorId));
        command.Parameters.Add(new NpgsqlParameter("p11", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);
        tx.Id = newId;
        tx.TenantId = tenantId;
        tx.CreatedId = actorId;
        tx.CreatedAt = nowText;
        return tx;
    }

    // ==================== REDEMPTIONS ====================
    public async Task<List<RewardRedemption>> ListRedemptionsAsync(string tenantId, string? userId = null, string? status = null, CancellationToken cancellationToken = default)
    {
        var list = new List<RewardRedemption>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        var sql = RedemptionSelect + " WHERE tenant_id = @p1";
        var paramIndex = 2;
        if (!string.IsNullOrEmpty(userId)) { sql += $" AND user_id = @p{paramIndex++}"; command.Parameters.Add(new NpgsqlParameter($"p{paramIndex - 1}", userId)); }
        if (!string.IsNullOrEmpty(status)) { sql += $" AND status = @p{paramIndex++}"; command.Parameters.Add(new NpgsqlParameter($"p{paramIndex - 1}", status)); }
        sql += " ORDER BY created_date DESC";
        command.CommandText = sql;
        command.Parameters.Add(new NpgsqlParameter("p1", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            list.Add(ReadRedemption(reader));
        return list;
    }

    public async Task<RewardRedemption?> GetRedemptionAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = RedemptionSelect + " WHERE id = @p1 AND tenant_id = @p2";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadRedemption(reader) : null;
    }

    public async Task<RewardRedemption> CreateRedemptionAsync(RewardRedemption redemption, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(redemption.TenantId);
        var nowText = TimeFmt.NowRfc3339();
        var newId = Guid.NewGuid().ToString();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO engagement_reward_redemptions (id, user_id, reward_id, reward_title, cost_points, status,
                approved_by, approved_by_name, approved_at, fulfilled_at, tracking_number, notes,
                tenant_id, created_id, created_date, updated_at)
            VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12, $13, $14, $15, $15)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(newId)));
        command.Parameters.Add(new NpgsqlParameter("p2", redemption.UserId));
        command.Parameters.Add(new NpgsqlParameter("p3", redemption.RewardId));
        command.Parameters.Add(new NpgsqlParameter("p4", redemption.RewardTitle));
        command.Parameters.Add(new NpgsqlParameter("p5", redemption.CostPoints));
        command.Parameters.Add(new NpgsqlParameter("p6", redemption.Status));
        command.Parameters.Add(new NpgsqlParameter("p7", redemption.ApprovedBy is null ? (object)DBNull.Value : redemption.ApprovedBy));
        command.Parameters.Add(new NpgsqlParameter("p8", redemption.ApprovedByName));
        command.Parameters.Add(new NpgsqlParameter("p9", string.IsNullOrEmpty(redemption.ApprovedAt) ? (object)DBNull.Value : DateTimeOffset.Parse(redemption.ApprovedAt)));
        command.Parameters.Add(new NpgsqlParameter("p10", string.IsNullOrEmpty(redemption.FulfilledAt) ? (object)DBNull.Value : DateTimeOffset.Parse(redemption.FulfilledAt)));
        command.Parameters.Add(new NpgsqlParameter("p11", redemption.TrackingNumber));
        command.Parameters.Add(new NpgsqlParameter("p12", redemption.Notes));
        command.Parameters.Add(new NpgsqlParameter("p13", tenantId));
        command.Parameters.Add(new NpgsqlParameter("p14", actorId));
        command.Parameters.Add(new NpgsqlParameter("p15", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);
        redemption.Id = newId;
        redemption.TenantId = tenantId;
        redemption.CreatedId = actorId;
        redemption.CreatedDate = nowText;
        redemption.UpdatedAt = nowText;
        return redemption;
    }

    public async Task<RewardRedemption> UpdateRedemptionAsync(RewardRedemption redemption, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(redemption.TenantId);
        var nowText = TimeFmt.NowRfc3339();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE engagement_reward_redemptions SET status = $2, approved_by = $3, approved_by_name = $4,
                approved_at = $5, fulfilled_at = $6, tracking_number = $7, notes = $8, updated_at = $9
            WHERE id = $1 AND tenant_id = $10
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(redemption.Id)));
        command.Parameters.Add(new NpgsqlParameter("p2", redemption.Status));
        command.Parameters.Add(new NpgsqlParameter("p3", redemption.ApprovedBy is null ? (object)DBNull.Value : redemption.ApprovedBy));
        command.Parameters.Add(new NpgsqlParameter("p4", redemption.ApprovedByName));
        command.Parameters.Add(new NpgsqlParameter("p5", string.IsNullOrEmpty(redemption.ApprovedAt) ? (object)DBNull.Value : DateTimeOffset.Parse(redemption.ApprovedAt)));
        command.Parameters.Add(new NpgsqlParameter("p6", string.IsNullOrEmpty(redemption.FulfilledAt) ? (object)DBNull.Value : DateTimeOffset.Parse(redemption.FulfilledAt)));
        command.Parameters.Add(new NpgsqlParameter("p7", redemption.TrackingNumber));
        command.Parameters.Add(new NpgsqlParameter("p8", redemption.Notes));
        command.Parameters.Add(new NpgsqlParameter("p9", nowText));
        command.Parameters.Add(new NpgsqlParameter("p10", tenantId));
        await command.ExecuteNonQueryAsync(cancellationToken);
        redemption.TenantId = tenantId;
        redemption.UpdatedAt = nowText;
        return redemption;
    }

    // ==================== BADGES ====================
    public async Task<List<Badge>> ListBadgesAsync(string tenantId, bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        var list = new List<Badge>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        var sql = BadgeSelect + " WHERE tenant_id = @p1";
        if (!includeInactive) sql += " AND is_active = true";
        sql += " ORDER BY created_date DESC";
        command.CommandText = sql;
        command.Parameters.Add(new NpgsqlParameter("p1", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            list.Add(ReadBadge(reader));
        return list;
    }

    public async Task<Badge?> GetBadgeAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = BadgeSelect + " WHERE id = @p1 AND tenant_id = @p2";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadBadge(reader) : null;
    }

    public async Task<Badge> CreateBadgeAsync(Badge badge, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(badge.TenantId);
        var nowText = TimeFmt.NowRfc3339();
        var newId = Guid.NewGuid().ToString();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO engagement_badges (id, code, name, description, image_url, criteria, points_value,
                is_active, tenant_id, created_id, created_date)
            VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(newId)));
        command.Parameters.Add(new NpgsqlParameter("p2", badge.Code));
        command.Parameters.Add(new NpgsqlParameter("p3", badge.Name));
        command.Parameters.Add(new NpgsqlParameter("p4", badge.Description));
        command.Parameters.Add(new NpgsqlParameter("p5", badge.ImageUrl));
        command.Parameters.Add(new NpgsqlParameter("p6", badge.Criteria));
        command.Parameters.Add(new NpgsqlParameter("p7", badge.PointsValue));
        command.Parameters.Add(new NpgsqlParameter("p8", badge.IsActive));
        command.Parameters.Add(new NpgsqlParameter("p9", tenantId));
        command.Parameters.Add(new NpgsqlParameter("p10", actorId));
        command.Parameters.Add(new NpgsqlParameter("p11", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);
        badge.Id = newId;
        badge.TenantId = tenantId;
        badge.CreatedId = actorId;
        badge.CreatedDate = nowText;
        return badge;
    }

    public async Task<Badge> UpdateBadgeAsync(Badge badge, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(badge.TenantId);
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE engagement_badges SET code = $2, name = $3, description = $4, image_url = $5, criteria = $6,
                points_value = $7, is_active = $8 WHERE id = $1 AND tenant_id = $9
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(badge.Id)));
        command.Parameters.Add(new NpgsqlParameter("p2", badge.Code));
        command.Parameters.Add(new NpgsqlParameter("p3", badge.Name));
        command.Parameters.Add(new NpgsqlParameter("p4", badge.Description));
        command.Parameters.Add(new NpgsqlParameter("p5", badge.ImageUrl));
        command.Parameters.Add(new NpgsqlParameter("p6", badge.Criteria));
        command.Parameters.Add(new NpgsqlParameter("p7", badge.PointsValue));
        command.Parameters.Add(new NpgsqlParameter("p8", badge.IsActive));
        command.Parameters.Add(new NpgsqlParameter("p9", tenantId));
        await command.ExecuteNonQueryAsync(cancellationToken);
        badge.TenantId = tenantId;
        return badge;
    }

    // ==================== TICKETS ====================
    public async Task<List<Ticket>> ListTicketsAsync(string tenantId, string? status = null, string? category = null,
        string? requesterId = null, string? assigneeId = null, CancellationToken cancellationToken = default)
    {
        var list = new List<Ticket>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        var sql = TicketSelect + " WHERE tenant_id = @p1 AND deleted_at IS NULL";
        var paramIndex = 2;
        if (!string.IsNullOrEmpty(status)) { sql += $" AND status = @p{paramIndex++}"; command.Parameters.Add(new NpgsqlParameter($"p{paramIndex - 1}", status)); }
        if (!string.IsNullOrEmpty(category)) { sql += $" AND category = @p{paramIndex++}"; command.Parameters.Add(new NpgsqlParameter($"p{paramIndex - 1}", category)); }
        if (!string.IsNullOrEmpty(requesterId)) { sql += $" AND requester_id = @p{paramIndex++}"; command.Parameters.Add(new NpgsqlParameter($"p{paramIndex - 1}", requesterId)); }
        if (!string.IsNullOrEmpty(assigneeId)) { sql += $" AND assignee_id = @p{paramIndex++}"; command.Parameters.Add(new NpgsqlParameter($"p{paramIndex - 1}", assigneeId)); }
        sql += " ORDER BY created_date DESC";
        command.CommandText = sql;
        command.Parameters.Add(new NpgsqlParameter("p1", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            list.Add(ReadTicket(reader));
        return list;
    }

    public async Task<Ticket?> GetTicketAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = TicketSelect + " WHERE id = @p1 AND tenant_id = @p2 AND deleted_at IS NULL";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadTicket(reader) : null;
    }

    public async Task<Ticket> CreateTicketAsync(Ticket ticket, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(ticket.TenantId);
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        var newId = Guid.NewGuid().ToString();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO engagement_tickets (id, ticket_number, title, description, category, priority, status,
                requester_id, requester_name, requester_email, assignee_id, assignee_name, department, location,
                sla_due_at, first_response_at, resolved_at, closed_at, satisfaction_rating, satisfaction_comment,
                tenant_id, created_id, updated_id, created_date, updated_date, created_at, updated_at)
            VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12, $13, $14, $15, $16, $17, $18, $19, $20,
                $21, $22, $22, $23, $23, $24, $24)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(newId)));
        command.Parameters.Add(new NpgsqlParameter("p2", ticket.TicketNumber));
        command.Parameters.Add(new NpgsqlParameter("p3", ticket.Title));
        command.Parameters.Add(new NpgsqlParameter("p4", ticket.Description));
        command.Parameters.Add(new NpgsqlParameter("p5", ticket.Category));
        command.Parameters.Add(new NpgsqlParameter("p6", ticket.Priority));
        command.Parameters.Add(new NpgsqlParameter("p7", ticket.Status));
        command.Parameters.Add(new NpgsqlParameter("p8", ticket.RequesterId));
        command.Parameters.Add(new NpgsqlParameter("p9", ticket.RequesterName));
        command.Parameters.Add(new NpgsqlParameter("p10", ticket.RequesterEmail));
        command.Parameters.Add(new NpgsqlParameter("p11", ticket.AssigneeId is null ? (object)DBNull.Value : ticket.AssigneeId));
        command.Parameters.Add(new NpgsqlParameter("p12", ticket.AssigneeName));
        command.Parameters.Add(new NpgsqlParameter("p13", ticket.Department));
        command.Parameters.Add(new NpgsqlParameter("p14", ticket.Location));
        command.Parameters.Add(new NpgsqlParameter("p15", string.IsNullOrEmpty(ticket.SlaDueAt) ? (object)DBNull.Value : DateTimeOffset.Parse(ticket.SlaDueAt)));
        command.Parameters.Add(new NpgsqlParameter("p16", string.IsNullOrEmpty(ticket.FirstResponseAt) ? (object)DBNull.Value : DateTimeOffset.Parse(ticket.FirstResponseAt)));
        command.Parameters.Add(new NpgsqlParameter("p17", string.IsNullOrEmpty(ticket.ResolvedAt) ? (object)DBNull.Value : DateTimeOffset.Parse(ticket.ResolvedAt)));
        command.Parameters.Add(new NpgsqlParameter("p18", string.IsNullOrEmpty(ticket.ClosedAt) ? (object)DBNull.Value : DateTimeOffset.Parse(ticket.ClosedAt)));
        command.Parameters.Add(new NpgsqlParameter("p19", ticket.SatisfactionRating is null ? (object)DBNull.Value : ticket.SatisfactionRating.Value));
        command.Parameters.Add(new NpgsqlParameter("p20", ticket.SatisfactionComment));
        command.Parameters.Add(new NpgsqlParameter("p21", tenantId));
        command.Parameters.Add(new NpgsqlParameter("p22", actorId));
        command.Parameters.Add(new NpgsqlParameter("p23", now));
        command.Parameters.Add(new NpgsqlParameter("p24", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);
        ticket.Id = newId;
        ticket.TenantId = tenantId;
        ticket.CreatedId = actorId;
        ticket.UpdatedId = actorId;
        ticket.CreatedDate = nowText;
        ticket.UpdatedDate = nowText;
        ticket.CreatedAt = nowText;
        ticket.UpdatedAt = nowText;
        return ticket;
    }

    public async Task<Ticket> UpdateTicketAsync(Ticket ticket, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(ticket.TenantId);
        var nowText = TimeFmt.NowRfc3339();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE engagement_tickets SET title = $2, description = $3, category = $4, priority = $5, status = $6,
                assignee_id = $7, assignee_name = $8, department = $9, location = $10, sla_due_at = $11,
                first_response_at = $12, resolved_at = $13, closed_at = $14, satisfaction_rating = $15,
                satisfaction_comment = $16, updated_id = $17, updated_date = $18, updated_at = $18
            WHERE id = $1 AND tenant_id = $19 AND deleted_at IS NULL
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(ticket.Id)));
        command.Parameters.Add(new NpgsqlParameter("p2", ticket.Title));
        command.Parameters.Add(new NpgsqlParameter("p3", ticket.Description));
        command.Parameters.Add(new NpgsqlParameter("p4", ticket.Category));
        command.Parameters.Add(new NpgsqlParameter("p5", ticket.Priority));
        command.Parameters.Add(new NpgsqlParameter("p6", ticket.Status));
        command.Parameters.Add(new NpgsqlParameter("p7", ticket.AssigneeId is null ? (object)DBNull.Value : ticket.AssigneeId));
        command.Parameters.Add(new NpgsqlParameter("p8", ticket.AssigneeName));
        command.Parameters.Add(new NpgsqlParameter("p9", ticket.Department));
        command.Parameters.Add(new NpgsqlParameter("p10", ticket.Location));
        command.Parameters.Add(new NpgsqlParameter("p11", string.IsNullOrEmpty(ticket.SlaDueAt) ? (object)DBNull.Value : DateTimeOffset.Parse(ticket.SlaDueAt)));
        command.Parameters.Add(new NpgsqlParameter("p12", string.IsNullOrEmpty(ticket.FirstResponseAt) ? (object)DBNull.Value : DateTimeOffset.Parse(ticket.FirstResponseAt)));
        command.Parameters.Add(new NpgsqlParameter("p13", string.IsNullOrEmpty(ticket.ResolvedAt) ? (object)DBNull.Value : DateTimeOffset.Parse(ticket.ResolvedAt)));
        command.Parameters.Add(new NpgsqlParameter("p14", string.IsNullOrEmpty(ticket.ClosedAt) ? (object)DBNull.Value : DateTimeOffset.Parse(ticket.ClosedAt)));
        command.Parameters.Add(new NpgsqlParameter("p15", ticket.SatisfactionRating is null ? (object)DBNull.Value : ticket.SatisfactionRating.Value));
        command.Parameters.Add(new NpgsqlParameter("p16", ticket.SatisfactionComment));
        command.Parameters.Add(new NpgsqlParameter("p17", actorId));
        command.Parameters.Add(new NpgsqlParameter("p18", nowText));
        command.Parameters.Add(new NpgsqlParameter("p19", tenantId));
        await command.ExecuteNonQueryAsync(cancellationToken);
        ticket.TenantId = tenantId;
        ticket.UpdatedId = actorId;
        ticket.UpdatedDate = nowText;
        ticket.UpdatedAt = nowText;
        return ticket;
    }

    public async Task SoftDeleteTicketAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return;
        var nowText = TimeFmt.NowRfc3339();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE engagement_tickets SET deleted_at = $2, updated_id = $3, updated_date = $4, updated_at = $4
            WHERE id = $1 AND tenant_id = $5 AND deleted_at IS NULL
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", nowText));
        command.Parameters.Add(new NpgsqlParameter("p3", actorId));
        command.Parameters.Add(new NpgsqlParameter("p4", nowText));
        command.Parameters.Add(new NpgsqlParameter("p5", TenantContext.TenantOrDefault(tenantId)));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    // ==================== TICKET COMMENTS ====================
    public async Task<List<TicketComment>> ListTicketCommentsAsync(string ticketId, string tenantId, CancellationToken cancellationToken = default)
    {
        var list = new List<TicketComment>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = CommentSelect + " WHERE ticket_id = @p1 AND tenant_id = @p2 ORDER BY created_date ASC";
        command.Parameters.Add(new NpgsqlParameter("p1", ticketId));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            list.Add(ReadComment(reader));
        return list;
    }

    public async Task<TicketComment> CreateTicketCommentAsync(TicketComment comment, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(comment.TenantId);
        var nowText = TimeFmt.NowRfc3339();
        var newId = Guid.NewGuid().ToString();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO engagement_ticket_comments (id, ticket_id, author_id, author_name, author_role,
                comment_type, body, is_edited, tenant_id, created_id, created_date, updated_at)
            VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $11)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(newId)));
        command.Parameters.Add(new NpgsqlParameter("p2", comment.TicketId));
        command.Parameters.Add(new NpgsqlParameter("p3", comment.AuthorId));
        command.Parameters.Add(new NpgsqlParameter("p4", comment.AuthorName));
        command.Parameters.Add(new NpgsqlParameter("p5", comment.AuthorRole));
        command.Parameters.Add(new NpgsqlParameter("p6", comment.CommentType));
        command.Parameters.Add(new NpgsqlParameter("p7", comment.Body));
        command.Parameters.Add(new NpgsqlParameter("p8", comment.IsEdited));
        command.Parameters.Add(new NpgsqlParameter("p9", tenantId));
        command.Parameters.Add(new NpgsqlParameter("p10", actorId));
        command.Parameters.Add(new NpgsqlParameter("p11", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);
        comment.Id = newId;
        comment.TenantId = tenantId;
        comment.CreatedId = actorId;
        comment.CreatedDate = nowText;
        comment.UpdatedAt = nowText;
        return comment;
    }

    public async Task<TicketComment> UpdateTicketCommentAsync(TicketComment comment, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(comment.TenantId);
        var nowText = TimeFmt.NowRfc3339();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE engagement_ticket_comments SET body = $2, is_edited = $3, updated_at = $4
            WHERE id = $1 AND tenant_id = $5
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(comment.Id)));
        command.Parameters.Add(new NpgsqlParameter("p2", comment.Body));
        command.Parameters.Add(new NpgsqlParameter("p3", comment.IsEdited));
        command.Parameters.Add(new NpgsqlParameter("p4", nowText));
        command.Parameters.Add(new NpgsqlParameter("p5", tenantId));
        await command.ExecuteNonQueryAsync(cancellationToken);
        comment.TenantId = tenantId;
        comment.UpdatedAt = nowText;
        return comment;
    }

    // ==================== TICKET ASSIGNMENTS ====================
    public async Task<List<TicketAssignmentHistory>> ListTicketAssignmentsAsync(string ticketId, string tenantId, CancellationToken cancellationToken = default)
    {
        var list = new List<TicketAssignmentHistory>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = AssignmentSelect + " WHERE ticket_id = @p1 AND tenant_id = @p2 ORDER BY assigned_at DESC";
        command.Parameters.Add(new NpgsqlParameter("p1", ticketId));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            list.Add(ReadAssignment(reader));
        return list;
    }

    public async Task<TicketAssignmentHistory> CreateTicketAssignmentAsync(TicketAssignmentHistory assignment, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(assignment.TenantId);
        var nowText = TimeFmt.NowRfc3339();
        var newId = Guid.NewGuid().ToString();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO engagement_ticket_assignments (id, ticket_id, assigned_to_id, assigned_to_name,
                assigned_by_id, assigned_by_name, reason, assigned_at, tenant_id)
            VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(newId)));
        command.Parameters.Add(new NpgsqlParameter("p2", assignment.TicketId));
        command.Parameters.Add(new NpgsqlParameter("p3", assignment.AssignedToId));
        command.Parameters.Add(new NpgsqlParameter("p4", assignment.AssignedToName));
        command.Parameters.Add(new NpgsqlParameter("p5", assignment.AssignedById));
        command.Parameters.Add(new NpgsqlParameter("p6", assignment.AssignedByName));
        command.Parameters.Add(new NpgsqlParameter("p7", assignment.Reason));
        command.Parameters.Add(new NpgsqlParameter("p8", nowText));
        command.Parameters.Add(new NpgsqlParameter("p9", tenantId));
        await command.ExecuteNonQueryAsync(cancellationToken);
        assignment.Id = newId;
        assignment.TenantId = tenantId;
        return assignment;
    }

    // ==================== TICKET ESCALATIONS ====================
    public async Task<List<TicketEscalation>> ListTicketEscalationsAsync(string ticketId, string tenantId, CancellationToken cancellationToken = default)
    {
        var list = new List<TicketEscalation>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = EscalationSelect + " WHERE ticket_id = @p1 AND tenant_id = @p2 ORDER BY escalated_at DESC";
        command.Parameters.Add(new NpgsqlParameter("p1", ticketId));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            list.Add(ReadEscalation(reader));
        return list;
    }

    public async Task<TicketEscalation> CreateTicketEscalationAsync(TicketEscalation escalation, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(escalation.TenantId);
        var nowText = TimeFmt.NowRfc3339();
        var newId = Guid.NewGuid().ToString();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO engagement_ticket_escalations (id, ticket_id, escalated_to_id, escalated_to_name,
                escalated_by_id, escalated_by_name, reason, escalated_at, tenant_id)
            VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(newId)));
        command.Parameters.Add(new NpgsqlParameter("p2", escalation.TicketId));
        command.Parameters.Add(new NpgsqlParameter("p3", escalation.EscalatedToId));
        command.Parameters.Add(new NpgsqlParameter("p4", escalation.EscalatedToName));
        command.Parameters.Add(new NpgsqlParameter("p5", escalation.EscalatedById));
        command.Parameters.Add(new NpgsqlParameter("p6", escalation.EscalatedByName));
        command.Parameters.Add(new NpgsqlParameter("p7", escalation.Reason));
        command.Parameters.Add(new NpgsqlParameter("p8", nowText));
        command.Parameters.Add(new NpgsqlParameter("p9", tenantId));
        await command.ExecuteNonQueryAsync(cancellationToken);
        escalation.Id = newId;
        escalation.TenantId = tenantId;
        return escalation;
    }

    // ==================== SLA POLICIES ====================
    public async Task<List<SlaPolicy>> ListSlaPoliciesAsync(string tenantId, bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        var list = new List<SlaPolicy>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        var sql = SlaSelect + " WHERE tenant_id = @p1";
        if (!includeInactive) sql += " AND is_active = true";
        sql += " ORDER BY category, priority";
        command.CommandText = sql;
        command.Parameters.Add(new NpgsqlParameter("p1", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            list.Add(ReadSla(reader));
        return list;
    }

    public async Task<SlaPolicy?> GetSlaPolicyAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = SlaSelect + " WHERE id = @p1 AND tenant_id = @p2";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadSla(reader) : null;
    }

    public async Task<SlaPolicy> CreateSlaPolicyAsync(SlaPolicy policy, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(policy.TenantId);
        var nowText = TimeFmt.NowRfc3339();
        var newId = Guid.NewGuid().ToString();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO engagement_sla_policies (id, name, category, priority, response_time_hours,
                resolution_time_hours, is_active, tenant_id, created_id, created_date)
            VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(newId)));
        command.Parameters.Add(new NpgsqlParameter("p2", policy.Name));
        command.Parameters.Add(new NpgsqlParameter("p3", policy.Category));
        command.Parameters.Add(new NpgsqlParameter("p4", policy.Priority));
        command.Parameters.Add(new NpgsqlParameter("p5", policy.ResponseTimeHours));
        command.Parameters.Add(new NpgsqlParameter("p6", policy.ResolutionTimeHours));
        command.Parameters.Add(new NpgsqlParameter("p7", policy.IsActive));
        command.Parameters.Add(new NpgsqlParameter("p8", tenantId));
        command.Parameters.Add(new NpgsqlParameter("p9", actorId));
        command.Parameters.Add(new NpgsqlParameter("p10", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);
        policy.Id = newId;
        policy.TenantId = tenantId;
        policy.CreatedId = actorId;
        policy.CreatedDate = nowText;
        return policy;
    }

    public async Task<SlaPolicy> UpdateSlaPolicyAsync(SlaPolicy policy, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(policy.TenantId);
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE engagement_sla_policies SET name = $2, category = $3, priority = $4, response_time_hours = $5,
                resolution_time_hours = $6, is_active = $7 WHERE id = $1 AND tenant_id = $8
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(policy.Id)));
        command.Parameters.Add(new NpgsqlParameter("p2", policy.Name));
        command.Parameters.Add(new NpgsqlParameter("p3", policy.Category));
        command.Parameters.Add(new NpgsqlParameter("p4", policy.Priority));
        command.Parameters.Add(new NpgsqlParameter("p5", policy.ResponseTimeHours));
        command.Parameters.Add(new NpgsqlParameter("p6", policy.ResolutionTimeHours));
        command.Parameters.Add(new NpgsqlParameter("p7", policy.IsActive));
        command.Parameters.Add(new NpgsqlParameter("p8", tenantId));
        await command.ExecuteNonQueryAsync(cancellationToken);
        policy.TenantId = tenantId;
        return policy;
    }

    // ==================== READERS ====================
    private static SurveyTemplate ReadSurvey(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0).ToString(),
        Code = reader.GetString(1),
        Title = reader.GetString(2),
        Description = reader.GetString(3),
        SurveyType = reader.GetString(4),
        Status = reader.GetString(5),
        IsAnonymous = reader.GetBoolean(6),
        AllowMultipleResponses = reader.GetBoolean(7),
        StartDate = reader.IsDBNull(8) ? null : TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(8)),
        EndDate = reader.IsDBNull(9) ? null : TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(9)),
        TargetAudienceJson = reader.GetString(10),
        TenantId = reader.GetString(11),
        CreatedId = reader.GetString(12),
        UpdatedId = reader.GetString(13),
        CreatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(14)),
        UpdatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(15)),
        CreatedAt = reader.GetString(16),
        UpdatedAt = reader.GetString(17),
        DeletedAt = reader.IsDBNull(18) ? null : TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(18))
    };

    private static SurveySection ReadSection(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0).ToString(),
        SurveyId = reader.GetString(1),
        Title = reader.GetString(2),
        Description = reader.GetString(3),
        SortOrder = reader.GetInt32(4),
        IsRequired = reader.GetBoolean(5),
        TenantId = reader.GetString(6),
        CreatedId = reader.GetString(7),
        CreatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(8))
    };

    private static SurveyQuestion ReadQuestion(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0).ToString(),
        SectionId = reader.GetString(1),
        Title = reader.GetString(2),
        Description = reader.GetString(3),
        QuestionType = reader.GetString(4),
        OptionsJson = reader.GetString(5),
        IsRequired = reader.GetBoolean(6),
        MinValue = reader.IsDBNull(7) ? null : reader.GetDecimal(7),
        MaxValue = reader.IsDBNull(8) ? null : reader.GetDecimal(8),
        SortOrder = reader.GetInt32(9),
        Weight = reader.GetDecimal(10),
        TenantId = reader.GetString(11),
        CreatedId = reader.GetString(12),
        CreatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(13))
    };

    private static SurveyResponse ReadResponse(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0).ToString(),
        SurveyId = reader.GetString(1),
        RespondentId = reader.IsDBNull(2) ? null : reader.GetString(2),
        RespondentName = reader.GetString(3),
        Status = reader.GetString(4),
        SubmittedAt = reader.IsDBNull(5) ? null : TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(5)),
        TenantId = reader.GetString(6),
        CreatedId = reader.GetString(7),
        CreatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(8)),
        UpdatedAt = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(9))
    };

    private static SurveyAnswer ReadAnswer(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0).ToString(),
        ResponseId = reader.GetString(1),
        QuestionId = reader.GetString(2),
        AnswerText = reader.GetString(3),
        AnswerValue = reader.IsDBNull(4) ? null : reader.GetDecimal(4),
        SelectedOptionIdsJson = reader.GetString(5),
        TenantId = reader.GetString(6),
        CreatedId = reader.GetString(7),
        CreatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(8))
    };

    private static Poll ReadPoll(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0).ToString(),
        Code = reader.GetString(1),
        Title = reader.GetString(2),
        Description = reader.GetString(3),
        PollType = reader.GetString(4),
        Status = reader.GetString(5),
        StartDate = reader.IsDBNull(6) ? null : TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(6)),
        EndDate = reader.IsDBNull(7) ? null : TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(7)),
        AllowAnonymous = reader.GetBoolean(8),
        AllowVoteChange = reader.GetBoolean(9),
        MaxVotesPerUser = reader.GetInt32(10),
        TargetAudienceJson = reader.GetString(11),
        TenantId = reader.GetString(12),
        CreatedId = reader.GetString(13),
        UpdatedId = reader.GetString(14),
        CreatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(15)),
        UpdatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(16)),
        CreatedAt = reader.GetString(17),
        UpdatedAt = reader.GetString(18),
        DeletedAt = reader.IsDBNull(19) ? null : TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(19))
    };

    private static PollOption ReadOption(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0).ToString(),
        PollId = reader.GetString(1),
        Title = reader.GetString(2),
        Description = reader.GetString(3),
        SortOrder = reader.GetInt32(4),
        Color = reader.GetString(5),
        TenantId = reader.GetString(6),
        CreatedId = reader.GetString(7),
        CreatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(8))
    };

    private static PollVote ReadVote(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0).ToString(),
        PollId = reader.GetString(1),
        OptionId = reader.GetString(2),
        VoterId = reader.IsDBNull(3) ? null : reader.GetString(3),
        VoterIp = reader.GetString(4),
        TenantId = reader.GetString(5),
        CreatedAt = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(6))
    };

    private static RewardCatalog ReadReward(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0).ToString(),
        Code = reader.GetString(1),
        Title = reader.GetString(2),
        Description = reader.GetString(3),
        Category = reader.GetString(4),
        CostPoints = reader.GetInt32(5),
        StockQuantity = reader.GetInt32(6),
        IsActive = reader.GetBoolean(7),
        StartDate = reader.IsDBNull(8) ? null : TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(8)),
        EndDate = reader.IsDBNull(9) ? null : TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(9)),
        ImageUrl = reader.GetString(10),
        Terms = reader.GetString(11),
        TenantId = reader.GetString(12),
        CreatedId = reader.GetString(13),
        UpdatedId = reader.GetString(14),
        CreatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(15)),
        UpdatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(16)),
        CreatedAt = reader.GetString(17),
        UpdatedAt = reader.GetString(18),
        DeletedAt = reader.IsDBNull(19) ? null : TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(19))
    };

    private static Recognition ReadRecognition(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0).ToString(),
        Code = reader.GetString(1),
        Title = reader.GetString(2),
        Message = reader.GetString(3),
        RecognitionType = reader.GetString(4),
        FromUserId = reader.GetString(5),
        FromUserName = reader.GetString(6),
        ToUserId = reader.GetString(7),
        ToUserName = reader.GetString(8),
        PointsAwarded = reader.GetInt32(9),
        BadgeId = reader.IsDBNull(10) ? null : reader.GetString(10),
        Visibility = reader.GetString(11),
        Status = reader.GetString(12),
        TenantId = reader.GetString(13),
        CreatedId = reader.GetString(14),
        CreatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(15))
    };

    private static UserPoints ReadUserPoints(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0).ToString(),
        UserId = reader.GetString(1),
        TenantId = reader.GetString(2),
        TotalPoints = reader.GetInt32(3),
        AvailablePoints = reader.GetInt32(4),
        LifetimeEarned = reader.GetInt32(5),
        LastUpdated = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(6))
    };

    private static PointsTransaction ReadPointsTx(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0).ToString(),
        UserId = reader.GetString(1),
        Type = reader.GetString(2),
        Amount = reader.GetInt32(3),
        ReferenceType = reader.GetString(4),
        ReferenceId = reader.GetString(5),
        Description = reader.GetString(6),
        BalanceAfter = reader.GetInt32(7),
        TenantId = reader.GetString(8),
        CreatedId = reader.GetString(9),
        CreatedAt = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(10))
    };

    private static RewardRedemption ReadRedemption(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0).ToString(),
        UserId = reader.GetString(1),
        RewardId = reader.GetString(2),
        RewardTitle = reader.GetString(3),
        CostPoints = reader.GetInt32(4),
        Status = reader.GetString(5),
        ApprovedBy = reader.IsDBNull(6) ? null : reader.GetString(6),
        ApprovedByName = reader.GetString(7),
        ApprovedAt = reader.IsDBNull(8) ? null : TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(8)),
        FulfilledAt = reader.IsDBNull(9) ? null : TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(9)),
        TrackingNumber = reader.GetString(10),
        Notes = reader.GetString(11),
        TenantId = reader.GetString(12),
        CreatedId = reader.GetString(13),
        CreatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(14)),
        UpdatedAt = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(15))
    };

    private static Badge ReadBadge(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0).ToString(),
        Code = reader.GetString(1),
        Name = reader.GetString(2),
        Description = reader.GetString(3),
        ImageUrl = reader.GetString(4),
        Criteria = reader.GetString(5),
        PointsValue = reader.GetInt32(6),
        IsActive = reader.GetBoolean(7),
        TenantId = reader.GetString(8),
        CreatedId = reader.GetString(9),
        CreatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(10))
    };

    private static Ticket ReadTicket(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0).ToString(),
        TicketNumber = reader.GetString(1),
        Title = reader.GetString(2),
        Description = reader.GetString(3),
        Category = reader.GetString(4),
        Priority = reader.GetString(5),
        Status = reader.GetString(6),
        RequesterId = reader.GetString(7),
        RequesterName = reader.GetString(8),
        RequesterEmail = reader.GetString(9),
        AssigneeId = reader.IsDBNull(10) ? null : reader.GetString(10),
        AssigneeName = reader.GetString(11),
        Department = reader.GetString(12),
        Location = reader.GetString(13),
        SlaDueAt = reader.IsDBNull(14) ? null : TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(14)),
        FirstResponseAt = reader.IsDBNull(15) ? null : TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(15)),
        ResolvedAt = reader.IsDBNull(16) ? null : TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(16)),
        ClosedAt = reader.IsDBNull(17) ? null : TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(17)),
        SatisfactionRating = reader.IsDBNull(18) ? null : reader.GetInt32(18),
        SatisfactionComment = reader.GetString(19),
        TenantId = reader.GetString(20),
        CreatedId = reader.GetString(21),
        UpdatedId = reader.GetString(22),
        CreatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(23)),
        UpdatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(24)),
        CreatedAt = reader.GetString(25),
        UpdatedAt = reader.GetString(26),
        DeletedAt = reader.IsDBNull(27) ? null : TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(27))
    };

    private static TicketComment ReadComment(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0).ToString(),
        TicketId = reader.GetString(1),
        AuthorId = reader.GetString(2),
        AuthorName = reader.GetString(3),
        AuthorRole = reader.GetString(4),
        CommentType = reader.GetString(5),
        Body = reader.GetString(6),
        IsEdited = reader.GetBoolean(7),
        TenantId = reader.GetString(8),
        CreatedId = reader.GetString(9),
        CreatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(10)),
        UpdatedAt = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(11))
    };

    private static TicketAssignmentHistory ReadAssignment(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0).ToString(),
        TicketId = reader.GetString(1),
        AssignedToId = reader.GetString(2),
        AssignedToName = reader.GetString(3),
        AssignedById = reader.GetString(4),
        AssignedByName = reader.GetString(5),
        Reason = reader.GetString(6),
        AssignedAt = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(7)),
        TenantId = reader.GetString(8)
    };

    private static TicketEscalation ReadEscalation(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0).ToString(),
        TicketId = reader.GetString(1),
        EscalatedToId = reader.GetString(2),
        EscalatedToName = reader.GetString(3),
        EscalatedById = reader.GetString(4),
        EscalatedByName = reader.GetString(5),
        Reason = reader.GetString(6),
        EscalatedAt = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(7)),
        TenantId = reader.GetString(8)
    };

    private static SlaPolicy ReadSla(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0).ToString(),
        Name = reader.GetString(1),
        Category = reader.GetString(2),
        Priority = reader.GetString(3),
        ResponseTimeHours = reader.GetInt32(4),
        ResolutionTimeHours = reader.GetInt32(5),
        IsActive = reader.GetBoolean(6),
        TenantId = reader.GetString(7),
        CreatedId = reader.GetString(8),
        CreatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(9))
    };
}
