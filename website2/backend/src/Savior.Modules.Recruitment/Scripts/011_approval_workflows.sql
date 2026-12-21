-- Savior.Modules.Recruitment — dynamic approval workflows & rule-based routing
-- Multi-level approval matrices triggered by rules (e.g. salary > ₹25 LPA routes to VP/CFO).
CREATE TABLE IF NOT EXISTS approval_workflows (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    code TEXT NOT NULL,
    name TEXT NOT NULL DEFAULT '',
    description TEXT NOT NULL DEFAULT '',
    entity_type TEXT NOT NULL DEFAULT 'requisition' CHECK (entity_type IN ('requisition','offer','jd_template')),
    is_active BOOLEAN NOT NULL DEFAULT true,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    updated_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,
    deleted_at TIMESTAMPTZ,
    UNIQUE (tenant_id, code)
);

CREATE TABLE IF NOT EXISTS approval_rules (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    workflow_id UUID REFERENCES approval_workflows(id) ON DELETE CASCADE,
    name TEXT NOT NULL DEFAULT '',
    condition_field TEXT NOT NULL DEFAULT '',
    condition_operator TEXT NOT NULL DEFAULT '' CHECK (condition_operator IN ('gt','gte','lt','lte','eq','neq','in','not_in')),
    condition_value TEXT NOT NULL DEFAULT '',
    action_route_to TEXT NOT NULL DEFAULT '',
    action_level INTEGER NOT NULL DEFAULT 1,
    is_active BOOLEAN NOT NULL DEFAULT true,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,
    deleted_at TIMESTAMPTZ
);

CREATE TABLE IF NOT EXISTS approval_instances (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    instance_no TEXT NOT NULL,
    requisition_id UUID REFERENCES position_requisitions(id) ON DELETE CASCADE,
    workflow_id UUID REFERENCES approval_workflows(id) ON DELETE SET NULL,
    status TEXT NOT NULL DEFAULT 'pending' CHECK (status IN ('pending','approved','rejected','on_hold','escalated')),
    current_level INTEGER NOT NULL DEFAULT 1,
    current_approver TEXT,
    current_approver_name TEXT,
    decided_by TEXT,
    decided_by_name TEXT,
    decided_at TIMESTAMPTZ,
    decision_comment TEXT NOT NULL DEFAULT '',
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    updated_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,
    deleted_at TIMESTAMPTZ,
    UNIQUE (tenant_id, instance_no)
);

CREATE TABLE IF NOT EXISTS approval_steps (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    instance_id UUID REFERENCES approval_instances(id) ON DELETE CASCADE,
    level_no INTEGER NOT NULL DEFAULT 1,
    approver_role TEXT NOT NULL DEFAULT '',
    approver_user TEXT,
    approver_user_name TEXT,
    status TEXT NOT NULL DEFAULT 'pending' CHECK (status IN ('pending','approved','rejected','skipped','escalated')),
    action_taken_at TIMESTAMPTZ,
    action_comment TEXT NOT NULL DEFAULT '',
    sla_due_at TIMESTAMPTZ,
    escalated_to TEXT,
    escalated_at TIMESTAMPTZ,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL
);

CREATE INDEX IF NOT EXISTS idx_approval_workflows_tenant ON approval_workflows(tenant_id);
CREATE INDEX IF NOT EXISTS idx_approval_rules_workflow ON approval_rules(workflow_id);
CREATE INDEX IF NOT EXISTS idx_approval_instances_tenant ON approval_instances(tenant_id);
CREATE INDEX IF NOT EXISTS idx_approval_instances_requisition ON approval_instances(requisition_id);
CREATE INDEX IF NOT EXISTS idx_approval_instances_status ON approval_instances(status);
CREATE INDEX IF NOT EXISTS idx_approval_steps_instance ON approval_steps(instance_id);
CREATE INDEX IF NOT EXISTS idx_approval_steps_status ON approval_steps(status);