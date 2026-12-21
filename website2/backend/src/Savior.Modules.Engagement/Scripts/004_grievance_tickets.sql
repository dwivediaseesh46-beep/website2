-- Savior.Modules.Engagement — Grievance / Helpdesk ticketing
CREATE TABLE IF NOT EXISTS engagement_tickets (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    ticket_number TEXT NOT NULL,
    title TEXT NOT NULL,
    description TEXT NOT NULL DEFAULT '',
    category TEXT NOT NULL DEFAULT 'other',
    priority TEXT NOT NULL DEFAULT 'medium',
    status TEXT NOT NULL DEFAULT 'open',
    requester_id TEXT NOT NULL,
    requester_name TEXT NOT NULL DEFAULT '',
    requester_email TEXT NOT NULL DEFAULT '',
    assignee_id TEXT,
    assignee_name TEXT NOT NULL DEFAULT '',
    department TEXT NOT NULL DEFAULT '',
    location TEXT NOT NULL DEFAULT '',
    sla_due_at TIMESTAMPTZ,
    first_response_at TIMESTAMPTZ,
    resolved_at TIMESTAMPTZ,
    closed_at TIMESTAMPTZ,
    satisfaction_rating INTEGER,
    satisfaction_comment TEXT NOT NULL DEFAULT '',
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    updated_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,
    deleted_at TIMESTAMPTZ
);

CREATE INDEX IF NOT EXISTS idx_engagement_tickets_number ON engagement_tickets(lower(ticket_number));
CREATE INDEX IF NOT EXISTS idx_engagement_tickets_tenant ON engagement_tickets(tenant_id);
CREATE INDEX IF NOT EXISTS idx_engagement_tickets_status ON engagement_tickets(status);
CREATE INDEX IF NOT EXISTS idx_engagement_tickets_priority ON engagement_tickets(priority);
CREATE INDEX IF NOT EXISTS idx_engagement_tickets_category ON engagement_tickets(category);
CREATE INDEX IF NOT EXISTS idx_engagement_tickets_requester ON engagement_tickets(requester_id);
CREATE INDEX IF NOT EXISTS idx_engagement_tickets_assignee ON engagement_tickets(assignee_id);
CREATE INDEX IF NOT EXISTS idx_engagement_tickets_sla_due ON engagement_tickets(sla_due_at);
CREATE INDEX IF NOT EXISTS idx_engagement_tickets_deleted ON engagement_tickets(deleted_at);

CREATE TABLE IF NOT EXISTS engagement_ticket_comments (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    ticket_id UUID NOT NULL REFERENCES engagement_tickets(id) ON DELETE CASCADE,
    author_id TEXT NOT NULL,
    author_name TEXT NOT NULL DEFAULT '',
    author_role TEXT NOT NULL DEFAULT '',
    comment_type TEXT NOT NULL DEFAULT 'public',
    body TEXT NOT NULL DEFAULT '',
    is_edited BOOLEAN NOT NULL DEFAULT false,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS idx_engagement_ticket_comments_ticket ON engagement_ticket_comments(ticket_id);
CREATE INDEX IF NOT EXISTS idx_engagement_ticket_comments_author ON engagement_ticket_comments(author_id);
CREATE INDEX IF NOT EXISTS idx_engagement_ticket_comments_tenant ON engagement_ticket_comments(tenant_id);

CREATE TABLE IF NOT EXISTS engagement_ticket_assignments (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    ticket_id UUID NOT NULL REFERENCES engagement_tickets(id) ON DELETE CASCADE,
    assigned_to_id TEXT NOT NULL,
    assigned_to_name TEXT NOT NULL DEFAULT '',
    assigned_by_id TEXT NOT NULL,
    assigned_by_name TEXT NOT NULL DEFAULT '',
    reason TEXT NOT NULL DEFAULT '',
    assigned_at TIMESTAMPTZ NOT NULL DEFAULT now(),
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001'
);

CREATE INDEX IF NOT EXISTS idx_engagement_ticket_assignments_ticket ON engagement_ticket_assignments(ticket_id);
CREATE INDEX IF NOT EXISTS idx_engagement_ticket_assignments_assignee ON engagement_ticket_assignments(assigned_to_id);
CREATE INDEX IF NOT EXISTS idx_engagement_ticket_assignments_tenant ON engagement_ticket_assignments(tenant_id);

CREATE TABLE IF NOT EXISTS engagement_sla_policies (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    name TEXT NOT NULL,
    category TEXT NOT NULL DEFAULT 'other',
    priority TEXT NOT NULL DEFAULT 'medium',
    response_time_hours INTEGER NOT NULL DEFAULT 24,
    resolution_time_hours INTEGER NOT NULL DEFAULT 72,
    is_active BOOLEAN NOT NULL DEFAULT true,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    CONSTRAINT engagement_sla_policies_cat_prio_unique UNIQUE (category, priority, tenant_id)
);

CREATE INDEX IF NOT EXISTS idx_engagement_sla_policies_tenant ON engagement_sla_policies(tenant_id);
CREATE INDEX IF NOT EXISTS idx_engagement_sla_policies_active ON engagement_sla_policies(is_active);

CREATE TABLE IF NOT EXISTS engagement_ticket_escalations (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    ticket_id UUID NOT NULL REFERENCES engagement_tickets(id) ON DELETE CASCADE,
    escalated_to_id TEXT NOT NULL,
    escalated_to_name TEXT NOT NULL DEFAULT '',
    escalated_by_id TEXT NOT NULL,
    escalated_by_name TEXT NOT NULL DEFAULT '',
    reason TEXT NOT NULL DEFAULT '',
    escalated_at TIMESTAMPTZ NOT NULL DEFAULT now(),
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001'
);

CREATE INDEX IF NOT EXISTS idx_engagement_ticket_escalations_ticket ON engagement_ticket_escalations(ticket_id);
CREATE INDEX IF NOT EXISTS idx_engagement_ticket_escalations_tenant ON engagement_ticket_escalations(tenant_id);
