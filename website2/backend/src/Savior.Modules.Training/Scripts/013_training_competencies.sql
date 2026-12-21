-- Savior.Modules.Training — competency matrix and skill management
CREATE TABLE IF NOT EXISTS training_competencies (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    code TEXT NOT NULL,
    name TEXT NOT NULL,
    description TEXT,
    category TEXT NOT NULL CHECK (category IN ('technical', 'behavioral', 'leadership', 'functional', 'compliance', 'domain')),
    proficiency_levels JSONB NOT NULL DEFAULT '["basic", "intermediate", "advanced", "expert"]'::jsonb,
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

CREATE UNIQUE INDEX IF NOT EXISTS uq_training_competencies_tenant_code
    ON training_competencies(tenant_id, lower(code)) WHERE deleted_at IS NULL;
CREATE INDEX IF NOT EXISTS idx_training_competencies_tenant ON training_competencies(tenant_id);
CREATE INDEX IF NOT EXISTS idx_training_competencies_category ON training_competencies(category);
CREATE INDEX IF NOT EXISTS idx_training_competencies_deleted ON training_competencies(deleted_at);

-- Role competency mapping (target proficiency for each role)
CREATE TABLE IF NOT EXISTS training_role_competencies (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    role_code TEXT NOT NULL,
    role_name TEXT NOT NULL,
    competency_id UUID NOT NULL REFERENCES training_competencies(id) ON DELETE CASCADE,
    target_proficiency TEXT NOT NULL,
    weight DECIMAL(3,2) DEFAULT 1.0,
    is_mandatory BOOLEAN NOT NULL DEFAULT true,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_id TEXT,
    updated_date TIMESTAMPTZ,
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,
    deleted_at TIMESTAMPTZ
);

CREATE UNIQUE INDEX IF NOT EXISTS uq_training_role_competencies_role_comp
    ON training_role_competencies(role_code, competency_id, tenant_id) WHERE deleted_at IS NULL;
CREATE INDEX IF NOT EXISTS idx_training_role_competencies_tenant ON training_role_competencies(tenant_id);
CREATE INDEX IF NOT EXISTS idx_training_role_competencies_role ON training_role_competencies(role_code);
CREATE INDEX IF NOT EXISTS idx_training_role_competencies_deleted ON training_role_competencies(deleted_at);

-- User competencies (current assessed proficiency)
CREATE TABLE IF NOT EXISTS training_user_competencies (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id TEXT NOT NULL,
    competency_id UUID NOT NULL REFERENCES training_competencies(id) ON DELETE CASCADE,
    current_proficiency TEXT NOT NULL,
    assessed_by TEXT,
    assessed_at TIMESTAMPTZ,
    evidence JSONB DEFAULT '{}'::jsonb,
    verified BOOLEAN NOT NULL DEFAULT false,
    verified_by TEXT,
    verified_at TIMESTAMPTZ,
    source TEXT DEFAULT 'self' CHECK (source IN ('self', 'manager', 'assessment', 'certification', 'training', 'peer', 'project')),
    expires_at TIMESTAMPTZ,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_id TEXT,
    updated_date TIMESTAMPTZ,
    created_at TEXT NOT NULL,
    updated_at TIMESTAMPTZ,
    deleted_at TIMESTAMPTZ
);

CREATE UNIQUE INDEX IF NOT EXISTS uq_training_user_competencies_user_comp
    ON training_user_competencies(user_id, competency_id, tenant_id) WHERE deleted_at IS NULL;
CREATE INDEX IF NOT EXISTS idx_training_user_competencies_tenant ON training_user_competencies(tenant_id);
CREATE INDEX IF NOT EXISTS idx_training_user_competencies_user ON training_user_competencies(user_id);
CREATE INDEX IF NOT EXISTS idx_training_user_competencies_deleted ON training_user_competencies(deleted_at);

-- Skill gap analysis results
CREATE TABLE IF NOT EXISTS training_skill_gaps (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id TEXT NOT NULL,
    role_code TEXT NOT NULL,
    competency_id UUID NOT NULL REFERENCES training_competencies(id) ON DELETE CASCADE,
    target_proficiency TEXT NOT NULL,
    current_proficiency TEXT,
    gap_level TEXT NOT NULL CHECK (gap_level IN ('none', 'low', 'medium', 'high', 'critical')),
    recommended_training_ids UUID[],
    recommended_learning_path_ids UUID[],
    priority INTEGER DEFAULT 1,
    status TEXT NOT NULL DEFAULT 'identified' CHECK (status IN ('identified', 'planned', 'in_progress', 'resolved', 'dismissed')),
    identified_at TIMESTAMPTZ NOT NULL DEFAULT now(),
    resolved_at TIMESTAMPTZ,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_id TEXT,
    updated_date TIMESTAMPTZ,
    created_at TEXT NOT NULL,
    updated_at TIMESTAMPTZ,
    deleted_at TIMESTAMPTZ
);

CREATE INDEX IF NOT EXISTS idx_training_skill_gaps_tenant ON training_skill_gaps(tenant_id);
CREATE INDEX IF NOT EXISTS idx_training_skill_gaps_user ON training_skill_gaps(user_id);
CREATE INDEX IF NOT EXISTS idx_training_skill_gaps_role ON training_skill_gaps(role_code);
CREATE INDEX IF NOT EXISTS idx_training_skill_gaps_status ON training_skill_gaps(status);
CREATE INDEX IF NOT EXISTS idx_training_skill_gaps_deleted ON training_skill_gaps(deleted_at);