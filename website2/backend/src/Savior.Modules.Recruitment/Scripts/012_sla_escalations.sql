-- Savior.Modules.Recruitment — SLA & escalation rules
-- Automated reminders & escalations when an approver delays signing off a requisition.
CREATE TABLE IF NOT EXISTS sla_policies (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    code TEXT NOT NULL,
    name TEXT NOT NULL DEFAULT '',
    entity_type TEXT NOT NULL DEFAULT 'requisition',
    sla_hours INTEGER NOT NULL DEFAULT 24,
    warning_threshold_hours INTEGER NOT NULL DEFAULT 4,
    escalate_after_hours INTEGER NOT NULL DEFAULT 48,
    escalate_to_role TEXT NOT NULL DEFAULT '',
    is_active BOOLEAN NOT NULL DEFAULT true,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,
    deleted_at TIMESTAMPTZ
);

CREATE TABLE IF NOT EXISTS sla_escalation_logs (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    instance_id UUID REFERENCES approval_instances(id) ON DELETE CASCADE,
    step_id UUID REFERENCES approval_steps(id) ON DELETE SET NULL,
    escalation_level INTEGER NOT NULL DEFAULT 0,
    escalated_to TEXT NOT NULL DEFAULT '',
    escalated_at TIMESTAMPTZ NOT NULL DEFAULT now(),
    reason TEXT NOT NULL DEFAULT '',
    resolved_at TIMESTAMPTZ,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_at TEXT NOT NULL
);

CREATE INDEX IF NOT EXISTS idx_sla_policies_tenant ON sla_policies(tenant_id);
CREATE INDEX IF NOT EXISTS idx_sla_escalation_logs_instance ON sla_escalation_logs(instance_id);
CREATE INDEX IF NOT EXISTS idx_sla_escalation_logs_escalated_at ON sla_escalation_logs(escalated_at);