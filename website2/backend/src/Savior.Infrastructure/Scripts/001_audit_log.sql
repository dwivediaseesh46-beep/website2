-- Savior.Infrastructure — audit log table (finance-grade trail)
CREATE TABLE IF NOT EXISTS audit_log (
    id TEXT PRIMARY KEY,
    action TEXT NOT NULL CHECK (action IN ('read','create','update','delete','approve','reject','login','logout','bootstrap_admin','download','upload')),
    entity TEXT NOT NULL,
    entity_id TEXT,
    actor_id TEXT,
    actor_role TEXT,
    ip TEXT,
    metadata TEXT,
    tenant_id TEXT,
    client_browser TEXT,
    host TEXT,
    old_value TEXT,
    new_value TEXT,
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_id TEXT,
    updated_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    created_at TEXT NOT NULL
);

CREATE INDEX IF NOT EXISTS idx_audit_log_created ON audit_log(created_at DESC);
CREATE INDEX IF NOT EXISTS idx_audit_log_entity ON audit_log(entity, entity_id);
CREATE INDEX IF NOT EXISTS idx_audit_log_actor ON audit_log(actor_id);

-- Widen legacy action CHECK to include document download/upload actions.
DO $$
DECLARE
    constraint_name TEXT;
    constraint_def TEXT;
BEGIN
    SELECT conname, pg_get_constraintdef(oid) INTO constraint_name, constraint_def
    FROM pg_constraint
    WHERE conrelid = 'audit_log'::regclass AND contype = 'c'
      AND pg_get_constraintdef(oid) LIKE '%bootstrap_admin%'
    LIMIT 1;
    IF constraint_name IS NOT NULL AND constraint_def NOT LIKE '%download%' THEN
        EXECUTE format('ALTER TABLE audit_log DROP CONSTRAINT %I', constraint_name);
        ALTER TABLE audit_log ADD CONSTRAINT audit_log_action_check
            CHECK (action IN ('read','create','update','delete','approve','reject','login','logout','bootstrap_admin','download','upload'));
    END IF;
END $$;

-- Enterprise columns for legacy audit_log rows.
ALTER TABLE audit_log ADD COLUMN IF NOT EXISTS tenant_id TEXT;
ALTER TABLE audit_log ADD COLUMN IF NOT EXISTS client_browser TEXT;
ALTER TABLE audit_log ADD COLUMN IF NOT EXISTS host TEXT;
ALTER TABLE audit_log ADD COLUMN IF NOT EXISTS old_value TEXT;
ALTER TABLE audit_log ADD COLUMN IF NOT EXISTS new_value TEXT;
ALTER TABLE audit_log ADD COLUMN IF NOT EXISTS created_id TEXT;
ALTER TABLE audit_log ADD COLUMN IF NOT EXISTS created_date TIMESTAMPTZ NOT NULL DEFAULT now();
ALTER TABLE audit_log ADD COLUMN IF NOT EXISTS updated_id TEXT;
ALTER TABLE audit_log ADD COLUMN IF NOT EXISTS updated_date TIMESTAMPTZ NOT NULL DEFAULT now();
