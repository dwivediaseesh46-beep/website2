-- Savior.Modules.Training — training program catalog
CREATE TABLE IF NOT EXISTS training_programs (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    code TEXT NOT NULL,
    title TEXT NOT NULL,
    category TEXT NOT NULL DEFAULT '',
    description TEXT NOT NULL DEFAULT '',
    agenda TEXT,
    prerequisites TEXT,
    trainer TEXT NOT NULL DEFAULT '',
    mode TEXT NOT NULL DEFAULT 'Online',
    duration_hours NUMERIC NOT NULL DEFAULT 2,
    scheduled_date DATE,
    scheduled_time TEXT NOT NULL DEFAULT '',
    venue TEXT NOT NULL DEFAULT '',
    seats INTEGER NOT NULL DEFAULT 30,
    enrolled_count INTEGER NOT NULL DEFAULT 0,
    is_active BOOLEAN NOT NULL DEFAULT true,
    is_published BOOLEAN NOT NULL DEFAULT true,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    updated_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,
    deleted_at TIMESTAMPTZ
);

CREATE UNIQUE INDEX IF NOT EXISTS uq_training_programs_tenant_code
    ON training_programs(tenant_id, lower(code)) WHERE deleted_at IS NULL;
CREATE INDEX IF NOT EXISTS idx_training_programs_tenant ON training_programs(tenant_id);
CREATE INDEX IF NOT EXISTS idx_training_programs_published ON training_programs(is_published, scheduled_date) WHERE deleted_at IS NULL;
CREATE INDEX IF NOT EXISTS idx_training_programs_deleted ON training_programs(deleted_at);
CREATE INDEX IF NOT EXISTS idx_training_programs_category ON training_programs(lower(category)) WHERE deleted_at IS NULL;
