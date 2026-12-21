-- Savior.Modules.Training — enhanced certificates with QR verification, digital signatures, expiry
CREATE TABLE IF NOT EXISTS training_certificates (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    enrollment_id UUID NOT NULL UNIQUE REFERENCES training_enrollments(id) ON DELETE CASCADE,
    assessment_attempt_id UUID REFERENCES training_assessment_attempts(id) ON DELETE SET NULL,
    certificate_no TEXT NOT NULL UNIQUE,
    qr_code_data TEXT NOT NULL,
    qr_code_image BYTEA,
    issued_at TIMESTAMPTZ NOT NULL DEFAULT now(),
    expires_at TIMESTAMPTZ,
    template_id UUID REFERENCES training_certificate_templates(id) ON DELETE SET NULL,
    recipient_name TEXT NOT NULL,
    recipient_email TEXT,
    course_title TEXT NOT NULL,
    course_category TEXT,
    completion_date DATE NOT NULL,
    total_hours DECIMAL(6,2),
    score DECIMAL(5,2),
    grade TEXT,
    digital_signature TEXT,
    signature_algorithm TEXT DEFAULT 'RSA-SHA256',
    verification_url TEXT NOT NULL,
    is_revoked BOOLEAN NOT NULL DEFAULT false,
    revoked_at TIMESTAMPTZ,
    revoked_reason TEXT,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_id TEXT,
    updated_date TIMESTAMPTZ,
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,
    deleted_at TIMESTAMPTZ
);

CREATE INDEX IF NOT EXISTS idx_training_certificates_tenant ON training_certificates(tenant_id);
CREATE INDEX IF NOT EXISTS idx_training_certificates_enrollment ON training_certificates(enrollment_id);
CREATE INDEX IF NOT EXISTS idx_training_certificates_no ON training_certificates(certificate_no);
CREATE INDEX IF NOT EXISTS idx_training_certificates_qr ON training_certificates(qr_code_data);
CREATE INDEX IF NOT EXISTS idx_training_certificates_expires ON training_certificates(expires_at) WHERE expires_at IS NOT NULL;
CREATE INDEX IF NOT EXISTS idx_training_certificates_revoked ON training_certificates(is_revoked);
CREATE INDEX IF NOT EXISTS idx_training_certificates_deleted ON training_certificates(deleted_at);

-- Certificate templates
CREATE TABLE IF NOT EXISTS training_certificate_templates (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    code TEXT NOT NULL,
    name TEXT NOT NULL,
    description TEXT,
    template_html TEXT NOT NULL,
    template_css TEXT,
    variables JSONB DEFAULT '{}'::jsonb,
    qr_position JSONB DEFAULT '{"x": 50, "y": 50, "size": 100}'::jsonb,
    signature_position JSONB DEFAULT '{"x": 50, "y": 80}'::jsonb,
    is_default BOOLEAN NOT NULL DEFAULT false,
    is_active BOOLEAN NOT NULL DEFAULT true,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_id TEXT,
    updated_date TIMESTAMPTZ,
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,
    deleted_at TIMESTAMPTZ
);

CREATE UNIQUE INDEX IF NOT EXISTS uq_training_certificate_templates_tenant_code
    ON training_certificate_templates(tenant_id, lower(code)) WHERE deleted_at IS NULL;
CREATE INDEX IF NOT EXISTS idx_training_certificate_templates_tenant ON training_certificate_templates(tenant_id);
CREATE INDEX IF NOT EXISTS idx_training_certificate_templates_deleted ON training_certificate_templates(deleted_at);