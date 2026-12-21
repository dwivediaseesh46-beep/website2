-- Savior.Modules.Recruitment — position & headcount management (workforce planning)
-- Links positions to org chart / cost centers / budget; tracks backfill vs net-new headcount.
CREATE TABLE IF NOT EXISTS positions (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    code TEXT NOT NULL,
    title TEXT NOT NULL DEFAULT '',
    department TEXT NOT NULL DEFAULT '',
    location TEXT NOT NULL DEFAULT '',
    job_grade TEXT NOT NULL DEFAULT '',
    job_band TEXT NOT NULL DEFAULT '',
    employment_type TEXT NOT NULL DEFAULT 'full-time',
    headcount_approved INTEGER NOT NULL DEFAULT 1,
    headcount_filled INTEGER NOT NULL DEFAULT 0,
    cost_center TEXT NOT NULL DEFAULT '',
    budget_code TEXT NOT NULL DEFAULT '',
    salary_min NUMERIC,
    salary_max NUMERIC,
    currency TEXT NOT NULL DEFAULT 'INR',
    is_backfill BOOLEAN NOT NULL DEFAULT false,
    replaced_position_id UUID REFERENCES positions(id) ON DELETE SET NULL,
    reports_to_position_id UUID REFERENCES positions(id) ON DELETE SET NULL,
    status TEXT NOT NULL DEFAULT 'active' CHECK (status IN ('active','frozen','closed')),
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

CREATE INDEX IF NOT EXISTS idx_positions_tenant ON positions(tenant_id);
CREATE INDEX IF NOT EXISTS idx_positions_department ON positions(department);
CREATE INDEX IF NOT EXISTS idx_positions_status ON positions(status);
CREATE INDEX IF NOT EXISTS idx_positions_deleted ON positions(deleted_at);
CREATE INDEX IF NOT EXISTS idx_positions_cost_center ON positions(cost_center);

CREATE TABLE IF NOT EXISTS position_requisitions (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    requisition_no TEXT NOT NULL,
    position_id UUID REFERENCES positions(id) ON DELETE SET NULL,
    title TEXT NOT NULL DEFAULT '',
    department TEXT NOT NULL DEFAULT '',
    location TEXT NOT NULL DEFAULT '',
    job_grade TEXT NOT NULL DEFAULT '',
    job_band TEXT NOT NULL DEFAULT '',
    employment_type TEXT NOT NULL DEFAULT 'full-time',
    headcount_requested INTEGER NOT NULL DEFAULT 1,
    requisition_type TEXT NOT NULL DEFAULT 'backfill' CHECK (requisition_type IN ('backfill','net_new')),
    cost_center TEXT NOT NULL DEFAULT '',
    budget_code TEXT NOT NULL DEFAULT '',
    salary_min NUMERIC,
    salary_max NUMERIC,
    currency TEXT NOT NULL DEFAULT 'INR',
    justification TEXT NOT NULL DEFAULT '',
    jd_template_id UUID REFERENCES jd_templates(id) ON DELETE SET NULL,
    jd_snapshot TEXT NOT NULL DEFAULT '',
    status TEXT NOT NULL DEFAULT 'draft' CHECK (status IN ('draft','submitted','pending_approval','approved','rejected','on_hold','closed','cancelled')),
    submitted_by TEXT,
    submitted_by_name TEXT,
    submitted_at TIMESTAMPTZ,
    approved_by TEXT,
    approved_at TIMESTAMPTZ,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    updated_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,
    deleted_at TIMESTAMPTZ,
    UNIQUE (tenant_id, requisition_no)
);

CREATE INDEX IF NOT EXISTS idx_position_requisitions_tenant ON position_requisitions(tenant_id);
CREATE INDEX IF NOT EXISTS idx_position_requisitions_status ON position_requisitions(status);
CREATE INDEX IF NOT EXISTS idx_position_requisitions_position ON position_requisitions(position_id);
CREATE INDEX IF NOT EXISTS idx_position_requisitions_deleted ON position_requisitions(deleted_at);
CREATE INDEX IF NOT EXISTS idx_position_requisitions_requisition_type ON position_requisitions(requisition_type);