-- Savior.Modules.Kpi - Appraisal cycles (360-degree cycle windows)
CREATE TABLE IF NOT EXISTS appraisal_cycles (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    code TEXT NOT NULL,
    name TEXT NOT NULL,
    description TEXT NOT NULL DEFAULT '',
    cycle_type TEXT NOT NULL DEFAULT 'annual',
    start_date TIMESTAMPTZ NOT NULL,
    end_date TIMESTAMPTZ NOT NULL,
    self_assessment_start TIMESTAMPTZ,
    self_assessment_end TIMESTAMPTZ,
    manager_review_start TIMESTAMPTZ,
    manager_review_end TIMESTAMPTZ,
    peer_review_start TIMESTAMPTZ,
    peer_review_end TIMESTAMPTZ,
    calibration_start TIMESTAMPTZ,
    calibration_end TIMESTAMPTZ,
    status TEXT NOT NULL DEFAULT 'draft',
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

CREATE INDEX IF NOT EXISTS idx_appraisal_cycles_code ON appraisal_cycles(lower(code));
CREATE INDEX IF NOT EXISTS idx_appraisal_cycles_tenant ON appraisal_cycles(tenant_id);
CREATE INDEX IF NOT EXISTS idx_appraisal_cycles_status ON appraisal_cycles(status);
CREATE INDEX IF NOT EXISTS idx_appraisal_cycles_dates ON appraisal_cycles(start_date, end_date);
CREATE INDEX IF NOT EXISTS idx_appraisal_cycles_deleted ON appraisal_cycles(deleted_at);
