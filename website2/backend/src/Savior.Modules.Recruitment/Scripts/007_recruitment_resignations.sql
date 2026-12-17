-- Savior.Modules.Recruitment — employee resignation intake (ResignationPage)
CREATE TABLE IF NOT EXISTS recruitment_resignations (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    full_name TEXT NOT NULL DEFAULT '',
    email TEXT NOT NULL DEFAULT '',
    employee_code TEXT NOT NULL DEFAULT '',
    department TEXT NOT NULL DEFAULT '',
    last_working_day DATE,
    reason TEXT NOT NULL DEFAULT '',
    notes TEXT NOT NULL DEFAULT '',
    status TEXT NOT NULL DEFAULT 'submitted' CHECK (status IN ('submitted','acknowledged','relieved','rejected')),
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    created_at TEXT NOT NULL
);

CREATE INDEX IF NOT EXISTS idx_recruitment_resignations_email ON recruitment_resignations(lower(email));
CREATE INDEX IF NOT EXISTS idx_recruitment_resignations_tenant ON recruitment_resignations(tenant_id);
