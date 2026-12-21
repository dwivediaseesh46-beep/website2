-- Savior.Infrastructure — cross-cutting soft-delete + audit columns
-- Adds deleted_at (and audit columns) to every table missing them.
-- Idempotent: uses ADD COLUMN IF NOT EXISTS. Safe to re-run.

-- ApiSalary
ALTER TABLE IF EXISTS salary_components
    ADD COLUMN IF NOT EXISTS created_id TEXT,
    ADD COLUMN IF NOT EXISTS updated_id TEXT,
    ADD COLUMN IF NOT EXISTS created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    ADD COLUMN IF NOT EXISTS updated_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMPTZ;

ALTER TABLE IF EXISTS payroll_runs
    ADD COLUMN IF NOT EXISTS created_id TEXT,
    ADD COLUMN IF NOT EXISTS updated_id TEXT,
    ADD COLUMN IF NOT EXISTS created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    ADD COLUMN IF NOT EXISTS updated_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMPTZ;

-- Identity
ALTER TABLE IF EXISTS sessions
    ADD COLUMN IF NOT EXISTS created_id TEXT,
    ADD COLUMN IF NOT EXISTS updated_id TEXT,
    ADD COLUMN IF NOT EXISTS created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    ADD COLUMN IF NOT EXISTS updated_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMPTZ;

-- CustomFields
ALTER TABLE IF EXISTS custom_field_values
    ADD COLUMN IF NOT EXISTS created_id TEXT,
    ADD COLUMN IF NOT EXISTS updated_id TEXT,
    ADD COLUMN IF NOT EXISTS created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    ADD COLUMN IF NOT EXISTS updated_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMPTZ;

-- Engagement
ALTER TABLE IF EXISTS engagement_survey_sections
    ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMPTZ;
ALTER TABLE IF EXISTS engagement_survey_questions
    ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMPTZ;
ALTER TABLE IF EXISTS engagement_survey_responses
    ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMPTZ;
ALTER TABLE IF EXISTS engagement_survey_answers
    ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMPTZ;
ALTER TABLE IF EXISTS engagement_poll_options
    ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMPTZ;
ALTER TABLE IF EXISTS engagement_poll_votes
    ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMPTZ;
ALTER TABLE IF EXISTS engagement_recognitions
    ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMPTZ;
ALTER TABLE IF EXISTS engagement_user_points
    ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMPTZ;
ALTER TABLE IF EXISTS engagement_points_transactions
    ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMPTZ;
ALTER TABLE IF EXISTS engagement_reward_redemptions
    ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMPTZ;
ALTER TABLE IF EXISTS engagement_badges
    ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMPTZ;
ALTER TABLE IF EXISTS engagement_ticket_comments
    ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMPTZ;
ALTER TABLE IF EXISTS engagement_ticket_assignments
    ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMPTZ;
ALTER TABLE IF EXISTS engagement_sla_policies
    ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMPTZ;
ALTER TABLE IF EXISTS engagement_ticket_escalations
    ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMPTZ;

-- Kpi
ALTER TABLE IF EXISTS kpi_targets
    ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMPTZ;
ALTER TABLE IF EXISTS kpi_results
    ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMPTZ;
ALTER TABLE IF EXISTS competencies
    ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMPTZ;
ALTER TABLE IF EXISTS competency_levels
    ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMPTZ;
ALTER TABLE IF EXISTS rating_scales
    ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMPTZ;
ALTER TABLE IF EXISTS rating_scale_levels
    ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMPTZ;
ALTER TABLE IF EXISTS appraisal_feedback
    ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMPTZ;
ALTER TABLE IF EXISTS appraisal_goals
    ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMPTZ;
ALTER TABLE IF EXISTS calibration_sessions
    ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMPTZ;

-- Leadership
ALTER TABLE IF EXISTS leadership_team
    ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMPTZ;

-- Training
ALTER TABLE IF EXISTS training_proctoring_events
    ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMPTZ;
ALTER TABLE IF EXISTS training_point_transactions
    ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMPTZ;
ALTER TABLE IF EXISTS training_leaderboard_entries
    ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMPTZ;

-- Recruitment
ALTER TABLE IF EXISTS recruitment_stage_history
    ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMPTZ;
ALTER TABLE IF EXISTS recruitment_resignations
    ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMPTZ;

-- Settings
ALTER TABLE IF EXISTS app_meta
    ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMPTZ;

-- Helpful indexes for soft-delete filtering
CREATE INDEX IF NOT EXISTS idx_salary_components_deleted ON salary_components(deleted_at);
CREATE INDEX IF NOT EXISTS idx_payroll_runs_deleted ON payroll_runs(deleted_at);
CREATE INDEX IF NOT EXISTS idx_sessions_deleted ON sessions(deleted_at);
CREATE INDEX IF NOT EXISTS idx_custom_field_values_deleted ON custom_field_values(deleted_at);
