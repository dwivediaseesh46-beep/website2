-- Savior.Modules.Kpi - Appraisal records, 360-degree feedback and goals
CREATE TABLE IF NOT EXISTS appraisals (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    cycle_id UUID NOT NULL REFERENCES appraisal_cycles(id) ON DELETE CASCADE,
    employee_id TEXT NOT NULL,
    manager_id TEXT,
    template_id UUID REFERENCES appraisal_templates(id) ON DELETE SET NULL,
    status TEXT NOT NULL DEFAULT 'draft',
    self_score NUMERIC(4,2),
    manager_score NUMERIC(4,2),
    peer_score NUMERIC(4,2),
    final_score NUMERIC(4,2),
    overall_rating TEXT,
    strengths TEXT NOT NULL DEFAULT '',
    improvement_areas TEXT NOT NULL DEFAULT '',
    goals TEXT NOT NULL DEFAULT '',
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    updated_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,
    deleted_at TIMESTAMPTZ
);

CREATE INDEX IF NOT EXISTS idx_appraisals_cycle ON appraisals(cycle_id);
CREATE INDEX IF NOT EXISTS idx_appraisals_employee ON appraisals(employee_id);
CREATE INDEX IF NOT EXISTS idx_appraisals_status ON appraisals(status);
CREATE INDEX IF NOT EXISTS idx_appraisals_tenant ON appraisals(tenant_id);
CREATE INDEX IF NOT EXISTS idx_appraisals_deleted ON appraisals(deleted_at);

CREATE TABLE IF NOT EXISTS appraisal_feedback (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    appraisal_id UUID NOT NULL REFERENCES appraisals(id) ON DELETE CASCADE,
    reviewer_id TEXT NOT NULL,
    reviewer_type TEXT NOT NULL DEFAULT 'manager',
    relationship TEXT NOT NULL DEFAULT '',
    competency_id UUID REFERENCES competencies(id) ON DELETE SET NULL,
    rating NUMERIC(4,2),
    comments TEXT NOT NULL DEFAULT '',
    strengths TEXT NOT NULL DEFAULT '',
    improvement_areas TEXT NOT NULL DEFAULT '',
    status TEXT NOT NULL DEFAULT 'pending',
    submitted_at TIMESTAMPTZ,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS idx_appraisal_feedback_appraisal ON appraisal_feedback(appraisal_id);
CREATE INDEX IF NOT EXISTS idx_appraisal_feedback_reviewer ON appraisal_feedback(reviewer_id);
CREATE INDEX IF NOT EXISTS idx_appraisal_feedback_competency ON appraisal_feedback(competency_id);
CREATE INDEX IF NOT EXISTS idx_appraisal_feedback_status ON appraisal_feedback(status);
CREATE INDEX IF NOT EXISTS idx_appraisal_feedback_tenant ON appraisal_feedback(tenant_id);

CREATE TABLE IF NOT EXISTS appraisal_goals (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    appraisal_id UUID NOT NULL REFERENCES appraisals(id) ON DELETE CASCADE,
    title TEXT NOT NULL,
    description TEXT NOT NULL DEFAULT '',
    goal_type TEXT NOT NULL DEFAULT 'kpi',
    target_date DATE,
    status TEXT NOT NULL DEFAULT 'not_started',
    progress NUMERIC(5,2) NOT NULL DEFAULT 0,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS idx_appraisal_goals_appraisal ON appraisal_goals(appraisal_id);
CREATE INDEX IF NOT EXISTS idx_appraisal_goals_status ON appraisal_goals(status);
CREATE INDEX IF NOT EXISTS idx_appraisal_goals_tenant ON appraisal_goals(tenant_id);

CREATE TABLE IF NOT EXISTS calibration_sessions (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    cycle_id UUID NOT NULL REFERENCES appraisal_cycles(id) ON DELETE CASCADE,
    name TEXT NOT NULL,
    description TEXT NOT NULL DEFAULT '',
    facilitator_id TEXT NOT NULL,
    participants JSONB NOT NULL DEFAULT '[]',
    status TEXT NOT NULL DEFAULT 'scheduled',
    scheduled_at TIMESTAMPTZ,
    completed_at TIMESTAMPTZ,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS idx_calibration_sessions_cycle ON calibration_sessions(cycle_id);
CREATE INDEX IF NOT EXISTS idx_calibration_sessions_status ON calibration_sessions(status);
CREATE INDEX IF NOT EXISTS idx_calibration_sessions_tenant ON calibration_sessions(tenant_id);
