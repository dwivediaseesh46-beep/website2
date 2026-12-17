-- Savior.Modules.Roles — enterprise columns migration for existing roles table
ALTER TABLE roles ADD COLUMN IF NOT EXISTS tenant_id TEXT NOT NULL DEFAULT 'T20261215000001';
ALTER TABLE roles ADD COLUMN IF NOT EXISTS created_id TEXT;
ALTER TABLE roles ADD COLUMN IF NOT EXISTS updated_id TEXT;
ALTER TABLE roles ADD COLUMN IF NOT EXISTS created_date TIMESTAMPTZ NOT NULL DEFAULT now();
ALTER TABLE roles ADD COLUMN IF NOT EXISTS updated_date TIMESTAMPTZ NOT NULL DEFAULT now();

CREATE INDEX IF NOT EXISTS idx_roles_tenant ON roles(tenant_id);

-- Backfill enterprise dates from legacy RFC3339 text timestamps.
UPDATE roles
SET created_date = created_at::timestamptz, updated_date = updated_at::timestamptz
WHERE created_at LIKE '20%';
