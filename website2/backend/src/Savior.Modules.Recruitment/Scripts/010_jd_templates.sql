-- Savior.Modules.Recruitment — Job Description (JD) Library
-- Standardized, pre-approved templates mapped to job grades, bands, competencies & compensation ranges.
CREATE TABLE IF NOT EXISTS jd_templates (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    code TEXT NOT NULL,
    title TEXT NOT NULL DEFAULT '',
    department TEXT NOT NULL DEFAULT '',
    job_grade TEXT NOT NULL DEFAULT '',
    job_band TEXT NOT NULL DEFAULT '',
    employment_type TEXT NOT NULL DEFAULT 'full-time',
    experience TEXT NOT NULL DEFAULT '',
    qualifications TEXT NOT NULL DEFAULT '',
    description TEXT NOT NULL DEFAULT '',
    responsibilities TEXT NOT NULL DEFAULT '',
    required_skills TEXT[] NOT NULL DEFAULT '{}',
    nice_to_have_skills TEXT[] NOT NULL DEFAULT '{}',
    competencies TEXT[] NOT NULL DEFAULT '{}',
    salary_min NUMERIC,
    salary_max NUMERIC,
    currency TEXT NOT NULL DEFAULT 'INR',
    is_approved BOOLEAN NOT NULL DEFAULT false,
    approved_by TEXT,
    approved_at TIMESTAMPTZ,
    version INTEGER NOT NULL DEFAULT 1,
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

CREATE INDEX IF NOT EXISTS idx_jd_templates_tenant ON jd_templates(tenant_id);
CREATE INDEX IF NOT EXISTS idx_jd_templates_grade_band ON jd_templates(job_grade, job_band);
CREATE INDEX IF NOT EXISTS idx_jd_templates_status ON jd_templates(is_approved, is_active);
CREATE INDEX IF NOT EXISTS idx_jd_templates_deleted ON jd_templates(deleted_at);