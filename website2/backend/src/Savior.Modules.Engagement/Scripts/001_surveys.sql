-- Savior.Modules.Engagement — Survey templates, sections, questions, responses, answers
CREATE TABLE IF NOT EXISTS engagement_surveys (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    code TEXT NOT NULL,
    title TEXT NOT NULL,
    description TEXT NOT NULL DEFAULT '',
    survey_type TEXT NOT NULL DEFAULT 'engagement',
    status TEXT NOT NULL DEFAULT 'draft',
    is_anonymous BOOLEAN NOT NULL DEFAULT false,
    allow_multiple_responses BOOLEAN NOT NULL DEFAULT false,
    start_date TIMESTAMPTZ,
    end_date TIMESTAMPTZ,
    target_audience JSONB NOT NULL DEFAULT '[]'::jsonb,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    updated_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,
    deleted_at TIMESTAMPTZ
);

CREATE INDEX IF NOT EXISTS idx_engagement_surveys_code ON engagement_surveys(lower(code));
CREATE INDEX IF NOT EXISTS idx_engagement_surveys_tenant ON engagement_surveys(tenant_id);
CREATE INDEX IF NOT EXISTS idx_engagement_surveys_status ON engagement_surveys(status);
CREATE INDEX IF NOT EXISTS idx_engagement_surveys_dates ON engagement_surveys(start_date, end_date);
CREATE INDEX IF NOT EXISTS idx_engagement_surveys_deleted ON engagement_surveys(deleted_at);

CREATE TABLE IF NOT EXISTS engagement_survey_sections (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    survey_id UUID NOT NULL REFERENCES engagement_surveys(id) ON DELETE CASCADE,
    title TEXT NOT NULL,
    description TEXT NOT NULL DEFAULT '',
    sort_order INTEGER NOT NULL DEFAULT 0,
    is_required BOOLEAN NOT NULL DEFAULT false,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS idx_engagement_survey_sections_survey ON engagement_survey_sections(survey_id);
CREATE INDEX IF NOT EXISTS idx_engagement_survey_sections_tenant ON engagement_survey_sections(tenant_id);

CREATE TABLE IF NOT EXISTS engagement_survey_questions (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    section_id UUID NOT NULL REFERENCES engagement_survey_sections(id) ON DELETE CASCADE,
    title TEXT NOT NULL,
    description TEXT NOT NULL DEFAULT '',
    question_type TEXT NOT NULL DEFAULT 'text',
    options JSONB NOT NULL DEFAULT '[]'::jsonb,
    is_required BOOLEAN NOT NULL DEFAULT false,
    min_value NUMERIC,
    max_value NUMERIC,
    sort_order INTEGER NOT NULL DEFAULT 0,
    weight NUMERIC NOT NULL DEFAULT 1,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS idx_engagement_survey_questions_section ON engagement_survey_questions(section_id);
CREATE INDEX IF NOT EXISTS idx_engagement_survey_questions_tenant ON engagement_survey_questions(tenant_id);
CREATE INDEX IF NOT EXISTS idx_engagement_survey_questions_type ON engagement_survey_questions(question_type);

CREATE TABLE IF NOT EXISTS engagement_survey_responses (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    survey_id UUID NOT NULL REFERENCES engagement_surveys(id) ON DELETE CASCADE,
    respondent_id TEXT,
    respondent_name TEXT NOT NULL DEFAULT '',
    status TEXT NOT NULL DEFAULT 'started',
    submitted_at TIMESTAMPTZ,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS idx_engagement_survey_responses_survey ON engagement_survey_responses(survey_id);
CREATE INDEX IF NOT EXISTS idx_engagement_survey_responses_respondent ON engagement_survey_responses(respondent_id);
CREATE INDEX IF NOT EXISTS idx_engagement_survey_responses_tenant ON engagement_survey_responses(tenant_id);
CREATE INDEX IF NOT EXISTS idx_engagement_survey_responses_status ON engagement_survey_responses(status);

CREATE TABLE IF NOT EXISTS engagement_survey_answers (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    response_id UUID NOT NULL REFERENCES engagement_survey_responses(id) ON DELETE CASCADE,
    question_id UUID NOT NULL REFERENCES engagement_survey_questions(id) ON DELETE CASCADE,
    answer_text TEXT NOT NULL DEFAULT '',
    answer_value NUMERIC,
    selected_option_ids JSONB NOT NULL DEFAULT '[]'::jsonb,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS idx_engagement_survey_answers_response ON engagement_survey_answers(response_id);
CREATE INDEX IF NOT EXISTS idx_engagement_survey_answers_question ON engagement_survey_answers(question_id);
CREATE INDEX IF NOT EXISTS idx_engagement_survey_answers_tenant ON engagement_survey_answers(tenant_id);
