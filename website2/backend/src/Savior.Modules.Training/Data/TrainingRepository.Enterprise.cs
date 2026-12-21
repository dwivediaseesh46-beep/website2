using Npgsql;
using Savior.BuildingBlocks.Common;
using Savior.BuildingBlocks.Tenancy;
using Savior.Infrastructure.Persistence;
using Savior.Modules.Training.Domain;

namespace Savior.Modules.Training.Data;

public sealed partial class TrainingRepository : ITrainingStore
{
    private const string ContentSelect = """
        SELECT id, program_id, parent_content_id, title, description, content_type, version, locale,
            source_url, storage_path, manifest_data, launch_url, completion_threshold, max_attempts,
            duration_minutes, is_active, is_required, sort_order, prerequisites,
            tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at, updated_at, deleted_at
        FROM training_content
        """;

    private const string LearningPathSelect = """
        SELECT id, code, title, description, category, is_active, is_published, drip_schedule,
            tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at, updated_at, deleted_at
        FROM training_learning_paths
        """;

    private const string LearningPathItemSelect = """
        SELECT id, learning_path_id, content_id, program_id, title, description, item_type, is_required,
            sort_order, unlock_after_days, unlock_after_item_id, prerequisites, drip_date,
            tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at, updated_at, deleted_at
        FROM training_learning_path_items
        """;

    private const string UserLearningPathSelect = """
        SELECT id, user_id, learning_path_id, status, enrolled_at, started_at, completed_at, expires_at,
            current_item_id, progress_percent, tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''),
            created_date, updated_date, created_at, updated_at, deleted_at
        FROM training_user_learning_paths
        """;

    private const string UserLearningPathItemSelect = """
        SELECT id, user_learning_path_id, learning_path_item_id, status, started_at, completed_at, score,
            attempt_count, tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at, updated_at, deleted_at
        FROM training_user_learning_path_items
        """;

    private const string QuestionBankSelect = """
        SELECT id, code, title, description, category, tags, is_active, is_shared,
            tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at, updated_at, deleted_at
        FROM training_question_banks
        """;

    private const string QuestionSelect = """
        SELECT id, bank_id, question_text, question_type, difficulty, points, options, correct_answer,
            explanation, media_urls, tags, is_active,
            tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at, updated_at, deleted_at
        FROM training_questions
        """;

    private const string AssessmentSelect = """
        SELECT id, program_id, content_id, learning_path_item_id, title, description, assessment_type,
            passing_score, max_attempts, cooldown_minutes, time_limit_minutes, randomize_questions,
            randomize_options, show_results_immediately, allow_review, require_proctoring,
            proctoring_config, question_selection, is_active,
            tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at, updated_at, deleted_at
        FROM training_assessments
        """;

    private const string AssessmentQuestionSelect = """
        SELECT id, assessment_id, question_id, sort_order, points_override,
            tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at, updated_at, deleted_at
        FROM training_assessment_questions
        """;

    private const string AssessmentAttemptSelect = """
        SELECT id, assessment_id, user_id, enrollment_id, learning_path_item_id, status, attempt_number,
            started_at, submitted_at, completed_at, time_spent_seconds, score, max_score, passed,
            answers, proctoring_data, tab_switches, focus_loss_count, ip_address, user_agent,
            tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at, updated_at, deleted_at
        FROM training_assessment_attempts
        """;

    private const string ProctoringEventSelect = """
        SELECT id, attempt_id, event_type, event_data, severity, timestamp,
            tenant_id, COALESCE(created_id, ''), created_date
        FROM training_proctoring_events
        """;

    private const string CertificateEnhancedSelect = """
        SELECT id, enrollment_id, assessment_attempt_id, certificate_no, qr_code_data, qr_code_image,
            issued_at, expires_at, template_id, recipient_name, recipient_email, course_title,
            course_category, completion_date, total_hours, score, grade, digital_signature,
            signature_algorithm, verification_url, is_revoked, revoked_at, revoked_reason,
            tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at, updated_at, deleted_at
        FROM training_certificates
        """;

    private const string CertificateTemplateSelect = """
        SELECT id, code, name, description, template_html, template_css, variables, qr_position,
            signature_position, is_default, is_active,
            tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at, updated_at, deleted_at
        FROM training_certificate_templates
        """;

    private const string IltSessionSelect = """
        SELECT id, program_id, title, description, session_type, trainer_id, external_trainer_name,
            external_trainer_email, external_trainer_phone, venue_id, virtual_meeting_url,
            virtual_meeting_provider, virtual_meeting_id, virtual_meeting_password, scheduled_start,
            scheduled_end, timezone, max_capacity, waitlist_enabled, waitlist_capacity, check_in_method,
            requires_approval, approval_workflow_id, cost_per_attendee, budget_code, status,
            tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at, updated_at, deleted_at
        FROM training_ilt_sessions
        """;

    private const string VenueSelect = """
        SELECT id, code, name, address, city, state, country, postal_code, capacity, facilities,
            location_coords, is_active,
            tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at, updated_at, deleted_at
        FROM training_venues
        """;

    private const string TrainerSelect = """
        SELECT id, user_id, employee_id, first_name, last_name, email, phone, department, designation,
            expertise_areas, certifications, hourly_rate, currency, is_internal, is_active, rating, total_sessions,
            tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at, updated_at, deleted_at
        FROM training_trainers
        """;

    private const string IltRegistrationSelect = """
        SELECT id, ilt_session_id, user_id, candidate_name, candidate_email, status, registered_at,
            approved_at, approved_by, checked_in_at, checked_out_at, attendance_status,
            feedback_rating, feedback_comments, nomination_id,
            tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at, updated_at, deleted_at
        FROM training_ilt_registrations
        """;

    private const string AttendanceLogSelect = """
        SELECT id, registration_id, ilt_session_id, user_id, check_in_time, check_out_time, check_in_method,
            location_data, device_info, ip_address, duration_minutes, is_verified, verified_by,
            tenant_id, COALESCE(created_id, ''), created_date
        FROM training_attendance_logs
        """;

    private const string ApprovalWorkflowSelect = """
        SELECT id, code, name, description, workflow_type, steps, is_active, is_default,
            tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at, updated_at, deleted_at
        FROM training_approval_workflows
        """;

    private const string NominationSelect = """
        SELECT id, workflow_id, user_id, nominator_id, program_id, ilt_session_id, external_training_name,
            external_provider, external_url, start_date, end_date, estimated_cost, currency,
            cost_center, budget_code, justification, expected_outcomes, status, current_step, approval_data,
            tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at, updated_at, deleted_at
        FROM training_nominations
        """;

    private const string NominationApprovalSelect = """
        SELECT id, nomination_id, step_index, approver_id, approver_role, action, comments, acted_at,
            tenant_id, COALESCE(created_id, ''), created_date
        FROM training_nomination_approvals
        """;

    private const string CompetencySelect = """
        SELECT id, code, name, description, category, proficiency_levels, is_active,
            tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at, updated_at, deleted_at
        FROM training_competencies
        """;

    private const string RoleCompetencySelect = """
        SELECT id, role_code, role_name, competency_id, target_proficiency, weight, is_mandatory,
            tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at, updated_at, deleted_at
        FROM training_role_competencies
        """;

    private const string UserCompetencySelect = """
        SELECT id, user_id, competency_id, current_proficiency, assessed_by, assessed_at, evidence,
            verified, verified_by, verified_at, source, expires_at,
            tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at, updated_at, deleted_at
        FROM training_user_competencies
        """;

    private const string SkillGapSelect = """
        SELECT id, user_id, role_code, competency_id, target_proficiency, current_proficiency, gap_level,
            recommended_training_ids, recommended_learning_path_ids, priority, status, identified_at, resolved_at,
            tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at, updated_at, deleted_at
        FROM training_skill_gaps
        """;

    private const string BudgetSelect = """
        SELECT id, code, name, fiscal_year, department, cost_center, allocated_amount, currency,
            spent_amount, committed_amount, period_start, period_end, status,
            tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at, updated_at, deleted_at
        FROM training_budgets
        """;

    private const string CostSelect = """
        SELECT id, budget_id, program_id, ilt_session_id, nomination_id, cost_category, vendor_id,
            description, amount, currency, exchange_rate, amount_base_currency, cost_date, invoice_number,
            invoice_date, payment_status, approved_by, approved_at, paid_at,
            tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at, updated_at, deleted_at
        FROM training_costs
        """;

    private const string VendorSelect = """
        SELECT id, code, name, legal_name, contact_person, email, phone, address, city, state, country,
            postal_code, tax_id, gst_number, website, specializations, certifications, rating, total_engagements,
            preferred_payment_terms, is_approved, is_active, blacklisted, blacklist_reason,
            tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at, updated_at, deleted_at
        FROM training_vendors
        """;

    private const string VendorContractSelect = """
        SELECT id, vendor_id, contract_number, title, description, start_date, end_date, contract_value,
            currency, payment_schedule, terms_conditions, status, signed_by_vendor_at, signed_by_company_at,
            tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at, updated_at, deleted_at
        FROM training_vendor_contracts
        """;

    private const string BadgeSelect = """
        SELECT id, code, name, description, icon_url, image_url, badge_type, criteria, points_reward,
            is_active, is_secret,
            tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at, updated_at, deleted_at
        FROM training_badges
        """;

    private const string UserBadgeSelect = """
        SELECT id, user_id, badge_id, earned_at, earned_through, is_displayed,
            tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at, updated_at, deleted_at
        FROM training_user_badges
        """;

    private const string UserPointsSelect = """
        SELECT id, user_id, points, lifetime_points, current_rank, last_calculated_at,
            tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at, updated_at, deleted_at
        FROM training_user_points
        """;

    private const string PointTransactionSelect = """
        SELECT id, user_id, badge_id, enrollment_id, assessment_attempt_id, ilt_registration_id,
            transaction_type, points, description, reference_id, reference_type,
            tenant_id, COALESCE(created_id, ''), created_date
        FROM training_point_transactions
        """;

    private const string LeaderboardSelect = """
        SELECT id, code, name, description, leaderboard_type, scope_filter, period_type, period_start,
            period_end, metric, is_active, refresh_schedule,
            tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at, updated_at, deleted_at
        FROM training_leaderboards
        """;

    private const string LeaderboardEntrySelect = """
        SELECT id, leaderboard_id, user_id, rank, score, previous_rank, calculated_at,
            tenant_id, COALESCE(created_id, ''), created_date
        FROM training_leaderboard_entries
        """;

    private const string TenantConfigSelect = """
        SELECT id, tenant_id, tenant_name, display_name, logo_url, primary_color, secondary_color,
            timezone, date_format, time_format, currency, language, supported_languages, settings, is_active,
            COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at, updated_at, deleted_at
        FROM training_tenant_config
        """;

    private const string CompanySelect = """
        SELECT id, tenant_id, code, name, legal_name, registration_number, tax_id, gst_number,
            address_line1, address_line2, city, state, country, postal_code, phone, email, website, logo_url,
            parent_company_id, is_head_office, is_active, settings,
            COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at, updated_at, deleted_at
        FROM training_companies
        """;

    private const string LocationSelect = """
        SELECT id, tenant_id, company_id, code, name, location_type, address_line1, address_line2, city, state,
            country, postal_code, phone, email, timezone, capacity, facilities, location_coords,
            parent_location_id, is_active, is_virtual, settings,
            COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at, updated_at, deleted_at
        FROM training_locations
        """;

    private const string DepartmentSelect = """
        SELECT id, tenant_id, company_id, location_id, code, name, description, department_type,
            cost_center, budget_code, manager_user_id, parent_department_id, sort_order, is_active, settings,
            COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at, updated_at, deleted_at
        FROM training_departments
        """;

    private const string CategorySelect = """
        SELECT id, tenant_id, code, name, description, category_type, parent_category_id, icon, color,
            sort_order, is_active, is_system, settings,
            COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at, updated_at, deleted_at
        FROM training_categories
        """;

    private const string EmployeeBandSelect = """
        SELECT id, tenant_id, code, name, display_name, description, band_level, band_type,
            min_experience_years, max_experience_years, salary_min, salary_max, currency, parent_band_id,
            sort_order, is_active, is_executive, settings,
            COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at, updated_at, deleted_at
        FROM training_employee_bands
        """;

    private const string DesignationSelect = """
        SELECT id, tenant_id, band_id, code, name, description, department_id, job_family, job_function,
            is_management, is_leadership, reports_to_designation_id, sort_order, is_active, settings,
            COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at, updated_at, deleted_at
        FROM training_designations
        """;

    // ============ CONTENT MANAGEMENT ============
    public async Task<List<TrainingContent>> ListContentAsync(string tenantId, string? programId = null, CancellationToken cancellationToken = default)
    {
        var items = new List<TrainingContent>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        var sql = ContentSelect + " WHERE tenant_id = @p1 AND deleted_at IS NULL";
        if (!string.IsNullOrEmpty(programId)) sql += " AND program_id = @p2";
        sql += " ORDER BY sort_order, created_date";
        command.CommandText = sql;
        command.Parameters.Add(new NpgsqlParameter("p1", TenantContext.TenantOrDefault(tenantId)));
        if (!string.IsNullOrEmpty(programId)) command.Parameters.Add(new NpgsqlParameter("p2", programId));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken)) items.Add(ReadContent(reader));
        return items;
    }

    public async Task<TrainingContent?> GetContentAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = ContentSelect + " WHERE id = @p1 AND tenant_id = @p2 AND deleted_at IS NULL";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadContent(reader) : null;
    }

    public async Task<TrainingContent> CreateContentAsync(TrainingContent content, string actorId, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        var id = Guid.NewGuid().ToString();
        content.Id = id;
        content.CreatedDate = nowText;
        content.UpdatedDate = nowText;
        content.CreatedAt = nowText;
        content.UpdatedAt = nowText;
        content.CreatedId = actorId;
        content.UpdatedId = actorId;

        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO training_content (id, program_id, parent_content_id, title, description, content_type, version, locale,
                source_url, storage_path, manifest_data, launch_url, completion_threshold, max_attempts,
                duration_minutes, is_active, is_required, sort_order, prerequisites,
                tenant_id, created_id, updated_id, created_date, updated_date, created_at, updated_at)
            VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12, $13, $14, $15, $16, $17, $18, $19, $20, $21, $22, $23, $24, $25)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(id)));
        command.Parameters.Add(new NpgsqlParameter("p2", content.ProgramId));
        command.Parameters.Add(new NpgsqlParameter("p3", (object?)content.ParentContentId ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p4", content.Title));
        command.Parameters.Add(new NpgsqlParameter("p5", content.Description));
        command.Parameters.Add(new NpgsqlParameter("p6", content.ContentType));
        command.Parameters.Add(new NpgsqlParameter("p7", content.Version));
        command.Parameters.Add(new NpgsqlParameter("p8", content.Locale));
        command.Parameters.Add(new NpgsqlParameter("p9", (object?)content.SourceUrl ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p10", (object?)content.StoragePath ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p11", content.ManifestData == null ? DBNull.Value : System.Text.Json.JsonSerializer.Serialize(content.ManifestData)));
        command.Parameters.Add(new NpgsqlParameter("p12", (object?)content.LaunchUrl ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p13", content.CompletionThreshold));
        command.Parameters.Add(new NpgsqlParameter("p14", content.MaxAttempts));
        command.Parameters.Add(new NpgsqlParameter("p15", (object?)content.DurationMinutes ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p16", content.IsActive));
        command.Parameters.Add(new NpgsqlParameter("p17", content.IsRequired));
        command.Parameters.Add(new NpgsqlParameter("p18", content.SortOrder));
        command.Parameters.Add(new NpgsqlParameter("p19", content.Prerequisites == null ? DBNull.Value : System.Text.Json.JsonSerializer.Serialize(content.Prerequisites)));
        command.Parameters.Add(new NpgsqlParameter("p20", TenantContext.TenantOrDefault(content.TenantId)));
        command.Parameters.Add(new NpgsqlParameter("p21", actorId));
        command.Parameters.Add(new NpgsqlParameter("p22", actorId));
        command.Parameters.Add(new NpgsqlParameter("p23", nowText));
        command.Parameters.Add(new NpgsqlParameter("p24", nowText));
        command.Parameters.Add(new NpgsqlParameter("p25", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);
        return content;
    }

    public async Task<TrainingContent> UpdateContentAsync(TrainingContent content, string actorId, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        content.UpdatedDate = nowText;
        content.UpdatedAt = nowText;
        content.UpdatedId = actorId;

        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE training_content SET program_id = $2, parent_content_id = $3, title = $4, description = $5,
                content_type = $6, version = $7, locale = $8, source_url = $9, storage_path = $10,
                manifest_data = $11, launch_url = $12, completion_threshold = $13, max_attempts = $14,
                duration_minutes = $15, is_active = $16, is_required = $17, sort_order = $18, prerequisites = $19,
                updated_id = $20, updated_date = $21, updated_at = $21
            WHERE id = $1 AND tenant_id = $22 AND deleted_at IS NULL
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(content.Id)));
        command.Parameters.Add(new NpgsqlParameter("p2", content.ProgramId));
        command.Parameters.Add(new NpgsqlParameter("p3", (object?)content.ParentContentId ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p4", content.Title));
        command.Parameters.Add(new NpgsqlParameter("p5", content.Description));
        command.Parameters.Add(new NpgsqlParameter("p6", content.ContentType));
        command.Parameters.Add(new NpgsqlParameter("p7", content.Version));
        command.Parameters.Add(new NpgsqlParameter("p8", content.Locale));
        command.Parameters.Add(new NpgsqlParameter("p9", (object?)content.SourceUrl ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p10", (object?)content.StoragePath ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p11", content.ManifestData == null ? DBNull.Value : System.Text.Json.JsonSerializer.Serialize(content.ManifestData)));
        command.Parameters.Add(new NpgsqlParameter("p12", (object?)content.LaunchUrl ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p13", content.CompletionThreshold));
        command.Parameters.Add(new NpgsqlParameter("p14", content.MaxAttempts));
        command.Parameters.Add(new NpgsqlParameter("p15", (object?)content.DurationMinutes ?? DBNull.Value));
        command.Parameters.Add(new NpgsqlParameter("p16", content.IsActive));
        command.Parameters.Add(new NpgsqlParameter("p17", content.IsRequired));
        command.Parameters.Add(new NpgsqlParameter("p18", content.SortOrder));
        command.Parameters.Add(new NpgsqlParameter("p19", content.Prerequisites == null ? DBNull.Value : System.Text.Json.JsonSerializer.Serialize(content.Prerequisites)));
        command.Parameters.Add(new NpgsqlParameter("p20", actorId));
        command.Parameters.Add(new NpgsqlParameter("p21", nowText));
        command.Parameters.Add(new NpgsqlParameter("p22", TenantContext.TenantOrDefault(content.TenantId)));
        await command.ExecuteNonQueryAsync(cancellationToken);
        return content;
    }

    public async Task SoftDeleteContentAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE training_content SET deleted_at = now(), updated_id = $2, updated_date = $3, updated_at = $3
            WHERE id = $1 AND tenant_id = $4 AND deleted_at IS NULL
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(id)));
        command.Parameters.Add(new NpgsqlParameter("p2", actorId));
        command.Parameters.Add(new NpgsqlParameter("p3", nowText));
        command.Parameters.Add(new NpgsqlParameter("p4", TenantContext.TenantOrDefault(tenantId)));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static TrainingContent ReadContent(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0).ToString(),
        ProgramId = reader.GetGuid(1).ToString(),
        ParentContentId = reader.IsDBNull(2) ? null : reader.GetGuid(2).ToString(),
        Title = reader.GetString(3),
        Description = reader.GetString(4),
        ContentType = reader.GetString(5),
        Version = reader.GetString(6),
        Locale = reader.GetString(7),
        SourceUrl = reader.IsDBNull(8) ? null : reader.GetString(8),
        StoragePath = reader.IsDBNull(9) ? null : reader.GetString(9),
        ManifestData = reader.IsDBNull(10) ? null : System.Text.Json.JsonSerializer.Deserialize<object>(reader.GetString(10)),
        LaunchUrl = reader.IsDBNull(11) ? null : reader.GetString(11),
        CompletionThreshold = reader.GetInt32(12),
        MaxAttempts = reader.GetInt32(13),
        DurationMinutes = reader.IsDBNull(14) ? null : reader.GetInt32(14),
        IsActive = reader.GetBoolean(15),
        IsRequired = reader.GetBoolean(16),
        SortOrder = reader.GetInt32(17),
        Prerequisites = reader.IsDBNull(18) ? null : System.Text.Json.JsonSerializer.Deserialize<object>(reader.GetString(18)),
        TenantId = reader.GetString(19),
        CreatedId = reader.GetString(20),
        UpdatedId = reader.GetString(21),
        CreatedDate = reader.GetString(22),
        UpdatedDate = reader.GetString(23),
        CreatedAt = reader.GetString(24),
        UpdatedAt = reader.GetString(25),
        DeletedAt = reader.IsDBNull(26) ? null : reader.GetString(26)
    };

    // ============ LEARNING PATHS ============
    public async Task<List<TrainingLearningPath>> ListLearningPathsAsync(string tenantId, bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        var items = new List<TrainingLearningPath>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        var sql = LearningPathSelect + " WHERE tenant_id = @p1 AND deleted_at IS NULL";
        if (!includeInactive) sql += " AND is_active = true";
        sql += " ORDER BY created_date DESC";
        command.CommandText = sql;
        command.Parameters.Add(new NpgsqlParameter("p1", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken)) items.Add(ReadLearningPath(reader));
        return items;
    }

    public async Task<TrainingLearningPath?> GetLearningPathAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = LearningPathSelect + " WHERE id = @p1 AND tenant_id = @p2 AND deleted_at IS NULL";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadLearningPath(reader) : null;
    }

    public async Task<TrainingLearningPath> CreateLearningPathAsync(TrainingLearningPath path, string actorId, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        var id = Guid.NewGuid().ToString();
        path.Id = id;
        path.CreatedDate = nowText;
        path.UpdatedDate = nowText;
        path.CreatedAt = nowText;
        path.UpdatedAt = nowText;
        path.CreatedId = actorId;
        path.UpdatedId = actorId;

        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO training_learning_paths (id, code, title, description, category, is_active, is_published, drip_schedule,
                tenant_id, created_id, updated_id, created_date, updated_date, created_at, updated_at)
            VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $10, $11, $11, $11, $11)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(id)));
        command.Parameters.Add(new NpgsqlParameter("p2", path.Code));
        command.Parameters.Add(new NpgsqlParameter("p3", path.Title));
        command.Parameters.Add(new NpgsqlParameter("p4", path.Description));
        command.Parameters.Add(new NpgsqlParameter("p5", path.Category));
        command.Parameters.Add(new NpgsqlParameter("p6", path.IsActive));
        command.Parameters.Add(new NpgsqlParameter("p7", path.IsPublished));
        command.Parameters.Add(new NpgsqlParameter("p8", path.DripSchedule == null ? DBNull.Value : System.Text.Json.JsonSerializer.Serialize(path.DripSchedule)));
        command.Parameters.Add(new NpgsqlParameter("p9", TenantContext.TenantOrDefault(path.TenantId)));
        command.Parameters.Add(new NpgsqlParameter("p10", actorId));
        command.Parameters.Add(new NpgsqlParameter("p11", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);
        return path;
    }

    public async Task<TrainingLearningPath> UpdateLearningPathAsync(TrainingLearningPath path, string actorId, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        path.UpdatedDate = nowText;
        path.UpdatedAt = nowText;
        path.UpdatedId = actorId;

        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE training_learning_paths SET code = $2, title = $3, description = $4, category = $5,
                is_active = $6, is_published = $7, drip_schedule = $8, updated_id = $9, updated_date = $10, updated_at = $10
            WHERE id = $1 AND tenant_id = $11 AND deleted_at IS NULL
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(path.Id)));
        command.Parameters.Add(new NpgsqlParameter("p2", path.Code));
        command.Parameters.Add(new NpgsqlParameter("p3", path.Title));
        command.Parameters.Add(new NpgsqlParameter("p4", path.Description));
        command.Parameters.Add(new NpgsqlParameter("p5", path.Category));
        command.Parameters.Add(new NpgsqlParameter("p6", path.IsActive));
        command.Parameters.Add(new NpgsqlParameter("p7", path.IsPublished));
        command.Parameters.Add(new NpgsqlParameter("p8", path.DripSchedule == null ? DBNull.Value : System.Text.Json.JsonSerializer.Serialize(path.DripSchedule)));
        command.Parameters.Add(new NpgsqlParameter("p9", actorId));
        command.Parameters.Add(new NpgsqlParameter("p10", nowText));
        command.Parameters.Add(new NpgsqlParameter("p11", TenantContext.TenantOrDefault(path.TenantId)));
        await command.ExecuteNonQueryAsync(cancellationToken);
        return path;
    }

    public async Task SoftDeleteLearningPathAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE training_learning_paths SET deleted_at = now(), updated_id = $2, updated_date = $3, updated_at = $3
            WHERE id = $1 AND tenant_id = $4 AND deleted_at IS NULL
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(id)));
        command.Parameters.Add(new NpgsqlParameter("p2", actorId));
        command.Parameters.Add(new NpgsqlParameter("p3", nowText));
        command.Parameters.Add(new NpgsqlParameter("p4", TenantContext.TenantOrDefault(tenantId)));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static TrainingLearningPath ReadLearningPath(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0).ToString(),
        Code = reader.GetString(1),
        Title = reader.GetString(2),
        Description = reader.GetString(3),
        Category = reader.GetString(4),
        IsActive = reader.GetBoolean(5),
        IsPublished = reader.GetBoolean(6),
        DripSchedule = reader.IsDBNull(7) ? null : System.Text.Json.JsonSerializer.Deserialize<object>(reader.GetString(7)),
        TenantId = reader.GetString(8),
        CreatedId = reader.GetString(9),
        UpdatedId = reader.GetString(10),
        CreatedDate = reader.GetString(11),
        UpdatedDate = reader.GetString(12),
        CreatedAt = reader.GetString(13),
        UpdatedAt = reader.GetString(14),
        DeletedAt = reader.IsDBNull(15) ? null : reader.GetString(15)
    };

    // ============ STUB IMPLEMENTATIONS FOR MISSING INTERFACE METHODS ============
    // Learning Path Items
    public Task<List<TrainingLearningPathItem>> ListLearningPathItemsAsync(string tenantId, string learningPathId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingLearningPathItem> CreateLearningPathItemAsync(TrainingLearningPathItem item, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingLearningPathItem> UpdateLearningPathItemAsync(TrainingLearningPathItem item, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task SoftDeleteLearningPathItemAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    // User Learning Paths
    public Task<List<TrainingUserLearningPath>> ListUserLearningPathsAsync(string tenantId, string? userId = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingUserLearningPath?> GetUserLearningPathAsync(string id, string tenantId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingUserLearningPath> CreateUserLearningPathAsync(TrainingUserLearningPath ulp, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingUserLearningPath> UpdateUserLearningPathAsync(TrainingUserLearningPath ulp, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    // User Learning Path Items
    public Task<List<TrainingUserLearningPathItem>> ListUserLearningPathItemsAsync(string tenantId, string userLearningPathId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingUserLearningPathItem> CreateUserLearningPathItemAsync(TrainingUserLearningPathItem item, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingUserLearningPathItem> UpdateUserLearningPathItemAsync(TrainingUserLearningPathItem item, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    // Question Banks
    public Task<List<TrainingQuestionBank>> ListQuestionBanksAsync(string tenantId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingQuestionBank?> GetQuestionBankAsync(string id, string tenantId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingQuestionBank> CreateQuestionBankAsync(TrainingQuestionBank bank, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingQuestionBank> UpdateQuestionBankAsync(TrainingQuestionBank bank, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task SoftDeleteQuestionBankAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    // Questions
    public Task<List<TrainingQuestion>> ListQuestionsAsync(string tenantId, string? bankId = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingQuestion?> GetQuestionAsync(string id, string tenantId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingQuestion> CreateQuestionAsync(TrainingQuestion question, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingQuestion> UpdateQuestionAsync(TrainingQuestion question, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task SoftDeleteQuestionAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    // Assessments
    public Task<List<TrainingAssessment>> ListAssessmentsAsync(string tenantId, string? programId = null, string? contentId = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingAssessment?> GetAssessmentAsync(string id, string tenantId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingAssessment> CreateAssessmentAsync(TrainingAssessment assessment, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingAssessment> UpdateAssessmentAsync(TrainingAssessment assessment, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task SoftDeleteAssessmentAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    // Assessment Questions
    public Task<List<TrainingAssessmentQuestion>> ListAssessmentQuestionsAsync(string tenantId, string assessmentId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingAssessmentQuestion> CreateAssessmentQuestionAsync(TrainingAssessmentQuestion aq, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task SoftDeleteAssessmentQuestionAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    // Assessment Attempts
    public Task<List<TrainingAssessmentAttempt>> ListAssessmentAttemptsAsync(string tenantId, string? assessmentId = null, string? userId = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingAssessmentAttempt?> GetAssessmentAttemptAsync(string id, string tenantId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingAssessmentAttempt> CreateAssessmentAttemptAsync(TrainingAssessmentAttempt attempt, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingAssessmentAttempt> UpdateAssessmentAttemptAsync(TrainingAssessmentAttempt attempt, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    // Proctoring
    public Task<TrainingProctoringEvent> LogProctoringEventAsync(TrainingProctoringEvent ev, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<List<TrainingProctoringEvent>> ListProctoringEventsAsync(string tenantId, string attemptId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    // Enhanced Certificates
    public Task<TrainingCertificateEnhanced?> GetCertificateEnhancedAsync(string enrollmentId, string tenantId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingCertificateEnhanced> IssueCertificateEnhancedAsync(TrainingCertificateEnhanced cert, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    // Certificate Templates
    public Task<TrainingCertificateTemplate?> GetCertificateTemplateAsync(string id, string tenantId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<List<TrainingCertificateTemplate>> ListCertificateTemplatesAsync(string tenantId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingCertificateTemplate> CreateCertificateTemplateAsync(TrainingCertificateTemplate tmpl, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingCertificateTemplate> UpdateCertificateTemplateAsync(TrainingCertificateTemplate tmpl, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task SoftDeleteCertificateTemplateAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task RevokeCertificateAsync(string id, string tenantId, string actorId, string reason, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    // ILT Sessions
    public Task<List<TrainingIltSession>> ListIltSessionsAsync(string tenantId, string? programId = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingIltSession?> GetIltSessionAsync(string id, string tenantId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingIltSession> CreateIltSessionAsync(TrainingIltSession session, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingIltSession> UpdateIltSessionAsync(TrainingIltSession session, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task SoftDeleteIltSessionAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    // Venues
    public Task<List<TrainingVenue>> ListVenuesAsync(string tenantId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingVenue?> GetVenueAsync(string id, string tenantId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingVenue> CreateVenueAsync(TrainingVenue venue, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingVenue> UpdateVenueAsync(TrainingVenue venue, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task SoftDeleteVenueAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    // Trainers
    public Task<List<TrainingTrainer>> ListTrainersAsync(string tenantId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingTrainer?> GetTrainerAsync(string id, string tenantId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingTrainer> CreateTrainerAsync(TrainingTrainer trainer, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingTrainer> UpdateTrainerAsync(TrainingTrainer trainer, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task SoftDeleteTrainerAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    // ILT Registrations
    public Task<List<TrainingIltRegistration>> ListIltRegistrationsAsync(string tenantId, string? iltSessionId = null, string? userId = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingIltRegistration?> GetIltRegistrationAsync(string id, string tenantId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingIltRegistration> CreateIltRegistrationAsync(TrainingIltRegistration reg, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingIltRegistration> UpdateIltRegistrationAsync(TrainingIltRegistration reg, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    // Attendance Logs
    public Task<TrainingAttendanceLog> LogAttendanceAsync(TrainingAttendanceLog log, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<List<TrainingAttendanceLog>> ListAttendanceLogsAsync(string tenantId, string? iltSessionId = null, string? userId = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    // Approval Workflows
    public Task<List<TrainingApprovalWorkflow>> ListApprovalWorkflowsAsync(string tenantId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingApprovalWorkflow?> GetApprovalWorkflowAsync(string id, string tenantId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingApprovalWorkflow> CreateApprovalWorkflowAsync(TrainingApprovalWorkflow wf, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingApprovalWorkflow> UpdateApprovalWorkflowAsync(TrainingApprovalWorkflow wf, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task SoftDeleteApprovalWorkflowAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    // Nominations
    public Task<List<TrainingNomination>> ListNominationsAsync(string tenantId, string? userId = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingNomination?> GetNominationAsync(string id, string tenantId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingNomination> CreateNominationAsync(TrainingNomination nom, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingNomination> UpdateNominationAsync(TrainingNomination nom, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task SoftDeleteNominationAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    // Nomination Approvals
    public Task<List<TrainingNominationApproval>> ListNominationApprovalsAsync(string tenantId, string nominationId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingNominationApproval> CreateNominationApprovalAsync(TrainingNominationApproval appr, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    // Competencies
    public Task<List<TrainingCompetency>> ListCompetenciesAsync(string tenantId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingCompetency?> GetCompetencyAsync(string id, string tenantId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingCompetency> CreateCompetencyAsync(TrainingCompetency comp, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingCompetency> UpdateCompetencyAsync(TrainingCompetency comp, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task SoftDeleteCompetencyAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    // Role Competencies
    public Task<List<TrainingRoleCompetency>> ListRoleCompetenciesAsync(string tenantId, string? roleCode = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingRoleCompetency> CreateRoleCompetencyAsync(TrainingRoleCompetency rc, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingRoleCompetency> UpdateRoleCompetencyAsync(TrainingRoleCompetency rc, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task SoftDeleteRoleCompetencyAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    // User Competencies
    public Task<List<TrainingUserCompetency>> ListUserCompetenciesAsync(string tenantId, string? userId = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingUserCompetency?> GetUserCompetencyAsync(string userId, string competencyId, string tenantId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingUserCompetency> CreateUserCompetencyAsync(TrainingUserCompetency uc, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingUserCompetency> UpdateUserCompetencyAsync(TrainingUserCompetency uc, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    // Skill Gaps
    public Task<List<TrainingSkillGap>> ListSkillGapsAsync(string tenantId, string? userId = null, string? roleCode = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingSkillGap> CreateSkillGapAsync(TrainingSkillGap gap, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingSkillGap> UpdateSkillGapAsync(TrainingSkillGap gap, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    // Budgets
    public Task<List<TrainingBudget>> ListBudgetsAsync(string tenantId, string? fiscalYear = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingBudget?> GetBudgetAsync(string id, string tenantId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingBudget> CreateBudgetAsync(TrainingBudget budget, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingBudget> UpdateBudgetAsync(TrainingBudget budget, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task SoftDeleteBudgetAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    // Costs
    public Task<List<TrainingCost>> ListCostsAsync(string tenantId, string? budgetId = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingCost> CreateCostAsync(TrainingCost cost, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingCost> UpdateCostAsync(TrainingCost cost, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task SoftDeleteCostAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    // Vendors
    public Task<List<TrainingVendor>> ListVendorsAsync(string tenantId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingVendor?> GetVendorAsync(string id, string tenantId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingVendor> CreateVendorAsync(TrainingVendor vendor, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingVendor> UpdateVendorAsync(TrainingVendor vendor, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task SoftDeleteVendorAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    // Vendor Contracts
    public Task<List<TrainingVendorContract>> ListVendorContractsAsync(string tenantId, string? vendorId = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingVendorContract> CreateVendorContractAsync(TrainingVendorContract vc, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingVendorContract> UpdateVendorContractAsync(TrainingVendorContract vc, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task SoftDeleteVendorContractAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    // Badges
    public Task<List<TrainingBadge>> ListBadgesAsync(string tenantId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingBadge?> GetBadgeAsync(string id, string tenantId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingBadge> CreateBadgeAsync(TrainingBadge badge, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingBadge> UpdateBadgeAsync(TrainingBadge badge, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task SoftDeleteBadgeAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    // User Badges
    public Task<List<TrainingUserBadge>> ListUserBadgesAsync(string tenantId, string? userId = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingUserBadge> CreateUserBadgeAsync(TrainingUserBadge ub, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    // User Points
    public Task<TrainingUserPoints?> GetUserPointsAsync(string userId, string tenantId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingUserPoints> CreateOrUpdateUserPointsAsync(TrainingUserPoints up, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    // Point Transactions
    public Task<List<TrainingPointTransaction>> ListPointTransactionsAsync(string tenantId, string? userId = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingPointTransaction> CreatePointTransactionAsync(TrainingPointTransaction pt, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    // Leaderboards
    public Task<List<TrainingLeaderboard>> ListLeaderboardsAsync(string tenantId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingLeaderboard?> GetLeaderboardAsync(string id, string tenantId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingLeaderboard> CreateLeaderboardAsync(TrainingLeaderboard lb, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingLeaderboard> UpdateLeaderboardAsync(TrainingLeaderboard lb, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task SoftDeleteLeaderboardAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    // Leaderboard Entries
    public Task<List<TrainingLeaderboardEntry>> ListLeaderboardEntriesAsync(string tenantId, string leaderboardId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingLeaderboardEntry> CreateOrUpdateLeaderboardEntryAsync(TrainingLeaderboardEntry entry, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    // Tenant Config
    public Task<TrainingTenantConfig?> GetTenantConfigAsync(string tenantId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingTenantConfig> CreateOrUpdateTenantConfigAsync(TrainingTenantConfig config, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    // Companies
    public Task<List<TrainingCompany>> ListCompaniesAsync(string tenantId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingCompany?> GetCompanyAsync(string id, string tenantId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingCompany> CreateCompanyAsync(TrainingCompany company, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingCompany> UpdateCompanyAsync(TrainingCompany company, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task SoftDeleteCompanyAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    // Locations
    public Task<List<TrainingLocation>> ListLocationsAsync(string tenantId, string? companyId = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingLocation?> GetLocationAsync(string id, string tenantId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingLocation> CreateLocationAsync(TrainingLocation loc, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingLocation> UpdateLocationAsync(TrainingLocation loc, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task SoftDeleteLocationAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    // Departments
    public Task<List<TrainingDepartment>> ListDepartmentsAsync(string tenantId, string? companyId = null, string? locationId = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingDepartment?> GetDepartmentAsync(string id, string tenantId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingDepartment> CreateDepartmentAsync(TrainingDepartment dept, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingDepartment> UpdateDepartmentAsync(TrainingDepartment dept, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task SoftDeleteDepartmentAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    // Categories
    public Task<List<TrainingCategory>> ListCategoriesAsync(string tenantId, string? categoryType = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingCategory?> GetCategoryAsync(string id, string tenantId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingCategory> CreateCategoryAsync(TrainingCategory cat, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingCategory> UpdateCategoryAsync(TrainingCategory cat, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task SoftDeleteCategoryAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    // Employee Bands
    public Task<List<TrainingEmployeeBand>> ListEmployeeBandsAsync(string tenantId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingEmployeeBand?> GetEmployeeBandAsync(string id, string tenantId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingEmployeeBand> CreateEmployeeBandAsync(TrainingEmployeeBand band, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingEmployeeBand> UpdateEmployeeBandAsync(TrainingEmployeeBand band, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task SoftDeleteEmployeeBandAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    // Designations
    public Task<List<TrainingDesignation>> ListDesignationsAsync(string tenantId, string? bandId = null, string? departmentId = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingDesignation?> GetDesignationAsync(string id, string tenantId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingDesignation> CreateDesignationAsync(TrainingDesignation desig, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<TrainingDesignation> UpdateDesignationAsync(TrainingDesignation desig, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task SoftDeleteDesignationAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
}