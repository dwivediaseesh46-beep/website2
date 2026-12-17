-- Savior.Modules.Recruitment — interview scheduling (calendar source of truth)
CREATE TABLE IF NOT EXISTS recruitment_interviews (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    application_id UUID NOT NULL REFERENCES recruitment_applications(id) ON DELETE CASCADE,
    job_post_id UUID REFERENCES job_posts(id) ON DELETE SET NULL,
    round TEXT NOT NULL DEFAULT 'hr',
    interview_date DATE NOT NULL,
    interview_time TEXT NOT NULL DEFAULT '10:00',
    scheduled_at TIMESTAMPTZ NOT NULL,
    duration_minutes INTEGER NOT NULL DEFAULT 60,
    interview_mode TEXT NOT NULL DEFAULT 'In-Person (Okhla HQ)',
    venue TEXT NOT NULL DEFAULT '',
    interviewers TEXT[] NOT NULL DEFAULT '{}',
    panel_notes TEXT NOT NULL DEFAULT '',
    status TEXT NOT NULL DEFAULT 'scheduled' CHECK (status IN ('scheduled','completed','cancelled','no_show')),
    outcome TEXT NOT NULL DEFAULT 'pending' CHECK (outcome IN ('pending','selected','rejected','on_hold')),
    feedback TEXT NOT NULL DEFAULT '',
    scheduled_by TEXT,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    updated_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,
    deleted_at TIMESTAMPTZ
);

CREATE INDEX IF NOT EXISTS idx_recruitment_interviews_application ON recruitment_interviews(application_id);
CREATE INDEX IF NOT EXISTS idx_recruitment_interviews_date ON recruitment_interviews(interview_date);
CREATE INDEX IF NOT EXISTS idx_recruitment_interviews_tenant ON recruitment_interviews(tenant_id);
CREATE INDEX IF NOT EXISTS idx_recruitment_interviews_deleted ON recruitment_interviews(deleted_at);
