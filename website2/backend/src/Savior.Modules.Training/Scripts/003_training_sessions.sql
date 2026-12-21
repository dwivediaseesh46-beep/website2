-- Savior.Modules.Training — training sessions (session-level schedule)
CREATE TABLE IF NOT EXISTS training_sessions (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    training_id UUID NOT NULL REFERENCES training_programs(id) ON DELETE CASCADE,
    title TEXT NOT NULL DEFAULT '',
    description TEXT NOT NULL DEFAULT '',
    trainer TEXT NOT NULL DEFAULT '',
    scheduled_date DATE,
    scheduled_time TEXT NOT NULL DEFAULT '',
    venue TEXT NOT NULL DEFAULT '',
    duration_hours NUMERIC NOT NULL DEFAULT 1,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS idx_training_sessions_tenant ON training_sessions(tenant_id);
CREATE INDEX IF NOT EXISTS idx_training_sessions_training ON training_sessions(training_id);
