-- Savior.Modules.Recruitment — hiring pipeline stage history (audit trail)
CREATE TABLE IF NOT EXISTS recruitment_stage_history (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    application_id UUID NOT NULL REFERENCES recruitment_applications(id) ON DELETE CASCADE,
    from_stage TEXT NOT NULL DEFAULT '',
    to_stage TEXT NOT NULL,
    changed_by TEXT,
    remark TEXT NOT NULL DEFAULT '',
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    created_at TEXT NOT NULL
);

CREATE INDEX IF NOT EXISTS idx_recruitment_stage_history_application ON recruitment_stage_history(application_id, created_at);
