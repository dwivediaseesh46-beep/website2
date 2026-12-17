-- Savior.Modules.Roles — roles catalog table (central data grid)
CREATE TABLE IF NOT EXISTS roles (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    code TEXT NOT NULL,
    label TEXT NOT NULL,
    description TEXT NOT NULL DEFAULT '',
    is_system BOOLEAN NOT NULL DEFAULT false,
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

CREATE INDEX IF NOT EXISTS idx_roles_code ON roles(lower(code));
