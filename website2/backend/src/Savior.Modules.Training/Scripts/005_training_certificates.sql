-- Savior.Modules.Training — training certificates
CREATE TABLE IF NOT EXISTS training_certificates (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    enrollment_id UUID NOT NULL UNIQUE REFERENCES training_enrollments(id) ON DELETE CASCADE,
    certificate_no TEXT NOT NULL UNIQUE,
    issued_at TIMESTAMPTZ NOT NULL DEFAULT now(),
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS idx_training_certificates_tenant ON training_certificates(tenant_id);
CREATE INDEX IF NOT EXISTS idx_training_certificates_enrollment ON training_certificates(enrollment_id);
