-- Savior.Modules.Training — nominations and approval workflows
CREATE TABLE IF NOT EXISTS training_approval_workflows (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    code TEXT NOT NULL,
    name TEXT NOT NULL,
    description TEXT,
    workflow_type TEXT NOT NULL DEFAULT 'nomination' CHECK (workflow_type IN ('nomination', 'budget', 'external_training', 'certification')),
    steps JSONB NOT NULL DEFAULT '[]'::jsonb,
    is_active BOOLEAN NOT NULL DEFAULT true,
    is_default BOOLEAN NOT NULL DEFAULT false,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_id TEXT,
    updated_date TIMESTAMPTZ,
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,
    deleted_at TIMESTAMPTZ
);

CREATE UNIQUE INDEX IF NOT EXISTS uq_training_approval_workflows_tenant_code
    ON training_approval_workflows(tenant_id, lower(code)) WHERE deleted_at IS NULL;
CREATE INDEX IF NOT EXISTS idx_training_approval_workflows_tenant ON training_approval_workflows(tenant_id);
CREATE INDEX IF NOT EXISTS idx_training_approval_workflows_deleted ON training_approval_workflows(deleted_at);

-- Nominations for external/paid workshops
CREATE TABLE IF NOT EXISTS training_nominations (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    workflow_id UUID REFERENCES training_approval_workflows(id) ON DELETE SET NULL,
    user_id TEXT NOT NULL,
    nominator_id TEXT,
    program_id UUID REFERENCES training_programs(id) ON DELETE SET NULL,
    ilt_session_id UUID REFERENCES training_ilt_sessions(id) ON DELETE SET NULL,
    external_training_name TEXT,
    external_provider TEXT,
    external_url TEXT,
    start_date DATE,
    end_date DATE,
    estimated_cost DECIMAL(12,2),
    currency TEXT DEFAULT 'INR',
    cost_center TEXT,
    budget_code TEXT,
    justification TEXT,
    expected_outcomes TEXT,
    status TEXT NOT NULL DEFAULT 'draft' CHECK (status IN ('draft', 'submitted', 'under_review', 'approved', 'rejected', 'cancelled', 'completed')),
    current_step INTEGER DEFAULT 0,
    approval_data JSONB DEFAULT '{}'::jsonb,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_id TEXT,
    updated_date TIMESTAMPTZ,
    created_at TEXT NOT NULL,
    updated_at TIMESTAMPTZ,
    deleted_at TIMESTAMPTZ
);

CREATE INDEX IF NOT EXISTS idx_training_nominations_tenant ON training_nominations(tenant_id);
CREATE INDEX IF NOT EXISTS idx_training_nominations_user ON training_nominations(user_id);
CREATE INDEX IF NOT EXISTS idx_training_nominations_workflow ON training_nominations(workflow_id);
CREATE INDEX IF NOT EXISTS idx_training_nominations_status ON training_nominations(status);
CREATE INDEX IF NOT EXISTS idx_training_nominations_deleted ON training_nominations(deleted_at);

-- Nomination approval history
CREATE TABLE IF NOT EXISTS training_nomination_approvals (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    nomination_id UUID NOT NULL REFERENCES training_nominations(id) ON DELETE CASCADE,
    step_index INTEGER NOT NULL,
    approver_id TEXT NOT NULL,
    approver_role TEXT,
    action TEXT NOT NULL CHECK (action IN ('approve', 'reject', 'request_info', 'delegate')),
    comments TEXT,
    acted_at TIMESTAMPTZ NOT NULL DEFAULT now(),
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS idx_training_nomination_approvals_nomination ON training_nomination_approvals(nomination_id);
CREATE INDEX IF NOT EXISTS idx_training_nomination_approvals_approver ON training_nomination_approvals(approver_id);