-- Savior.Modules.Kpi - Appraisal templates
CREATE TABLE IF NOT EXISTS appraisal_templates (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    code TEXT NOT NULL,
    name TEXT NOT NULL,
    description TEXT NOT NULL DEFAULT '',
    template_type TEXT NOT NULL DEFAULT 'individual',
    framework_id UUID REFERENCES competency_frameworks(id) ON DELETE SET NULL,
    scale_id UUID REFERENCES rating_scales(id) ON DELETE SET NULL,
    sections JSONB NOT NULL DEFAULT '[]',
    is_default BOOLEAN NOT NULL DEFAULT false,
    is_active BOOLEAN NOT NULL DEFAULT true,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    updated_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,
    deleted_at TIMESTAMPTZ
);

CREATE INDEX IF NOT EXISTS idx_appraisal_templates_code ON appraisal_templates(lower(code));
CREATE INDEX IF NOT EXISTS idx_appraisal_templates_tenant ON appraisal_templates(tenant_id);
CREATE INDEX IF NOT EXISTS idx_appraisal_templates_type ON appraisal_templates(template_type);
CREATE INDEX IF NOT EXISTS idx_appraisal_templates_deleted ON appraisal_templates(deleted_at);
