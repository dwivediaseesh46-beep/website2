-- Savior.Modules.Recruitment — job posts / vacancies (JD, required skills, openings)
CREATE TABLE IF NOT EXISTS job_posts (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    code TEXT NOT NULL,
    title TEXT NOT NULL,
    department TEXT NOT NULL DEFAULT '',
    locations TEXT NOT NULL DEFAULT '',
    employment_type TEXT NOT NULL DEFAULT 'full-time',
    experience TEXT NOT NULL DEFAULT '',
    description TEXT NOT NULL DEFAULT '',
    responsibilities TEXT NOT NULL DEFAULT '',
    required_skills TEXT[] NOT NULL DEFAULT '{}',
    nice_to_have_skills TEXT[] NOT NULL DEFAULT '{}',
    qualifications TEXT NOT NULL DEFAULT '',
    openings INTEGER NOT NULL DEFAULT 1,
    salary_min NUMERIC,
    salary_max NUMERIC,
    currency TEXT NOT NULL DEFAULT 'INR',
    status TEXT NOT NULL DEFAULT 'open' CHECK (status IN ('draft','open','on_hold','closed')),
    application_deadline DATE,
    published_at TIMESTAMPTZ,
    closed_at TIMESTAMPTZ,
    posted_by TEXT,
    user_id TEXT,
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

CREATE INDEX IF NOT EXISTS idx_job_posts_status ON job_posts(status);
CREATE INDEX IF NOT EXISTS idx_job_posts_tenant ON job_posts(tenant_id);
CREATE INDEX IF NOT EXISTS idx_job_posts_department ON job_posts(department);
CREATE INDEX IF NOT EXISTS idx_job_posts_deleted ON job_posts(deleted_at);
