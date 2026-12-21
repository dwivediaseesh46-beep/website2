-- Savior.Modules.Training — training enrollments
CREATE TABLE IF NOT EXISTS training_enrollments (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    training_id UUID NOT NULL REFERENCES training_programs(id) ON DELETE CASCADE,
    candidate_name TEXT NOT NULL,
    user_id TEXT NOT NULL,
    status TEXT NOT NULL DEFAULT 'enrolled',
    enrolled_at TIMESTAMPTZ NOT NULL DEFAULT now(),
    started_at TIMESTAMPTZ,
    completed_at TIMESTAMPTZ,
    scheduled_date DATE,
    mode TEXT,
    feedback_rating INTEGER CHECK (feedback_rating BETWEEN 1 AND 5),
    feedback_comments TEXT,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE UNIQUE INDEX IF NOT EXISTS uq_training_enrollments_user_program
    ON training_enrollments(training_id, user_id) WHERE status <> 'dropped';
CREATE INDEX IF NOT EXISTS idx_training_enrollments_tenant ON training_enrollments(tenant_id);
CREATE INDEX IF NOT EXISTS idx_training_enrollments_training ON training_enrollments(training_id);
CREATE INDEX IF NOT EXISTS idx_training_enrollments_user ON training_enrollments(user_id);
CREATE INDEX IF NOT EXISTS idx_training_enrollments_status ON training_enrollments(status);
