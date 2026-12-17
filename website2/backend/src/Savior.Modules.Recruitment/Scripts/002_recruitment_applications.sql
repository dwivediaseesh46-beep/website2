-- Savior.Modules.Recruitment — candidate applications (hiring pipeline)
CREATE TABLE IF NOT EXISTS recruitment_applications (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    application_no TEXT NOT NULL,
    job_post_id UUID REFERENCES job_posts(id) ON DELETE CASCADE,
    role_title TEXT NOT NULL DEFAULT '',
    full_name TEXT NOT NULL,
    email TEXT NOT NULL,
    phone TEXT NOT NULL DEFAULT '',
    preferred_city TEXT NOT NULL DEFAULT '',
    current_company TEXT NOT NULL DEFAULT '',
    current_role_title TEXT NOT NULL DEFAULT '',
    total_experience_years NUMERIC,
    notice_period_days INTEGER,
    current_ctc TEXT NOT NULL DEFAULT '',
    expected_ctc TEXT NOT NULL DEFAULT '',
    linkedin_url TEXT NOT NULL DEFAULT '',
    summary TEXT NOT NULL DEFAULT '',
    cover_note TEXT NOT NULL DEFAULT '',
    resume_file_name TEXT NOT NULL DEFAULT '',
    resume_mime_type TEXT NOT NULL DEFAULT '',
    resume_data_url TEXT NOT NULL DEFAULT '',
    source TEXT NOT NULL DEFAULT 'careers',
    stage TEXT NOT NULL DEFAULT 'applied'
        CHECK (stage IN ('applied','screening','interview','assessment','offer','hired','rejected','withdrawn')),
    candidate_username TEXT NOT NULL DEFAULT '',
    confirmed_by TEXT NOT NULL DEFAULT '',
    confirmed_at TIMESTAMPTZ,
    hr_notes TEXT NOT NULL DEFAULT '',
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    updated_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,
    deleted_at TIMESTAMPTZ,
    UNIQUE (tenant_id, application_no)
);

CREATE INDEX IF NOT EXISTS idx_recruitment_applications_job ON recruitment_applications(job_post_id);
CREATE INDEX IF NOT EXISTS idx_recruitment_applications_email ON recruitment_applications(lower(email));
CREATE INDEX IF NOT EXISTS idx_recruitment_applications_stage ON recruitment_applications(stage);
CREATE INDEX IF NOT EXISTS idx_recruitment_applications_tenant ON recruitment_applications(tenant_id);
CREATE INDEX IF NOT EXISTS idx_recruitment_applications_deleted ON recruitment_applications(deleted_at);
