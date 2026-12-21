-- Savior.Modules.Training — question banks and assessments
CREATE TABLE IF NOT EXISTS training_question_banks (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    code TEXT NOT NULL,
    title TEXT NOT NULL,
    description TEXT,
    category TEXT,
    tags TEXT[],
    is_active BOOLEAN NOT NULL DEFAULT true,
    is_shared BOOLEAN NOT NULL DEFAULT false,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_id TEXT,
    updated_date TIMESTAMPTZ,
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,
    deleted_at TIMESTAMPTZ
);

CREATE UNIQUE INDEX IF NOT EXISTS uq_training_question_banks_tenant_code
    ON training_question_banks(tenant_id, lower(code)) WHERE deleted_at IS NULL;
CREATE INDEX IF NOT EXISTS idx_training_question_banks_tenant ON training_question_banks(tenant_id);
CREATE INDEX IF NOT EXISTS idx_training_question_banks_tags ON training_question_banks USING GIN(tags);
CREATE INDEX IF NOT EXISTS idx_training_question_banks_deleted ON training_question_banks(deleted_at);

-- Questions in banks
CREATE TABLE IF NOT EXISTS training_questions (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    bank_id UUID NOT NULL REFERENCES training_question_banks(id) ON DELETE CASCADE,
    question_text TEXT NOT NULL,
    question_type TEXT NOT NULL CHECK (question_type IN ('SINGLE_CHOICE', 'MULTI_CHOICE', 'TRUE_FALSE', 'SHORT_ANSWER', 'ESSAY', 'SCENARIO', 'MATCHING', 'ORDERING', 'HOTSPOT')),
    difficulty TEXT NOT NULL DEFAULT 'medium' CHECK (difficulty IN ('easy', 'medium', 'hard')),
    points INTEGER NOT NULL DEFAULT 1,
    options JSONB NOT NULL DEFAULT '[]'::jsonb,
    correct_answer JSONB NOT NULL,
    explanation TEXT,
    media_urls JSONB DEFAULT '[]'::jsonb,
    tags TEXT[],
    is_active BOOLEAN NOT NULL DEFAULT true,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_id TEXT,
    updated_date TIMESTAMPTZ,
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,
    deleted_at TIMESTAMPTZ
);

CREATE INDEX IF NOT EXISTS idx_training_questions_bank ON training_questions(bank_id);
CREATE INDEX IF NOT EXISTS idx_training_questions_type ON training_questions(question_type);
CREATE INDEX IF NOT EXISTS idx_training_questions_difficulty ON training_questions(difficulty);
CREATE INDEX IF NOT EXISTS idx_training_questions_tags ON training_questions USING GIN(tags);
CREATE INDEX IF NOT EXISTS idx_training_questions_deleted ON training_questions(deleted_at);

-- Assessments (exams/quizzes linked to content or programs)
CREATE TABLE IF NOT EXISTS training_assessments (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    program_id UUID REFERENCES training_programs(id) ON DELETE SET NULL,
    content_id UUID REFERENCES training_content(id) ON DELETE SET NULL,
    learning_path_item_id UUID REFERENCES training_learning_path_items(id) ON DELETE SET NULL,
    title TEXT NOT NULL,
    description TEXT,
    assessment_type TEXT NOT NULL DEFAULT 'quiz' CHECK (assessment_type IN ('quiz', 'exam', 'pre_assessment', 'post_assessment', 'practice', 'survey')),
    passing_score INTEGER NOT NULL DEFAULT 70,
    max_attempts INTEGER NOT NULL DEFAULT 3,
    cooldown_minutes INTEGER DEFAULT 60,
    time_limit_minutes INTEGER,
    randomize_questions BOOLEAN NOT NULL DEFAULT true,
    randomize_options BOOLEAN NOT NULL DEFAULT true,
    show_results_immediately BOOLEAN NOT NULL DEFAULT true,
    allow_review BOOLEAN NOT NULL DEFAULT true,
    require_proctoring BOOLEAN NOT NULL DEFAULT false,
    proctoring_config JSONB DEFAULT '{}'::jsonb,
    question_selection JSONB NOT NULL DEFAULT '{"mode": "all"}'::jsonb,
    is_active BOOLEAN NOT NULL DEFAULT true,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_id TEXT,
    updated_date TIMESTAMPTZ,
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,
    deleted_at TIMESTAMPTZ
);

CREATE INDEX IF NOT EXISTS idx_training_assessments_tenant ON training_assessments(tenant_id);
CREATE INDEX IF NOT EXISTS idx_training_assessments_program ON training_assessments(program_id);
CREATE INDEX IF NOT EXISTS idx_training_assessments_content ON training_assessments(content_id);
CREATE INDEX IF NOT EXISTS idx_training_assessments_type ON training_assessments(assessment_type);
CREATE INDEX IF NOT EXISTS idx_training_assessments_deleted ON training_assessments(deleted_at);

-- Assessment questions (linking questions from banks to assessments)
CREATE TABLE IF NOT EXISTS training_assessment_questions (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    assessment_id UUID NOT NULL REFERENCES training_assessments(id) ON DELETE CASCADE,
    question_id UUID NOT NULL REFERENCES training_questions(id) ON DELETE CASCADE,
    sort_order INTEGER NOT NULL DEFAULT 0,
    points_override INTEGER,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_id TEXT,
    updated_date TIMESTAMPTZ,
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,
    deleted_at TIMESTAMPTZ
);

CREATE UNIQUE INDEX IF NOT EXISTS uq_training_assessment_questions_assessment_question
    ON training_assessment_questions(assessment_id, question_id) WHERE deleted_at IS NULL;
CREATE INDEX IF NOT EXISTS idx_training_assessment_questions_assessment ON training_assessment_questions(assessment_id);
CREATE INDEX IF NOT EXISTS idx_training_assessment_questions_deleted ON training_assessment_questions(deleted_at);