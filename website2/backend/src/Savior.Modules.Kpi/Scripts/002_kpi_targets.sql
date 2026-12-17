-- Savior.Modules.Kpi — KPI targets per period
CREATE TABLE IF NOT EXISTS kpi_targets (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    metric_id TEXT NOT NULL,
    period TEXT NOT NULL,
    target_value NUMERIC(12,2) NOT NULL DEFAULT 0,
    actual_value NUMERIC(12,2) NOT NULL DEFAULT 0,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS idx_kpi_targets_metric ON kpi_targets(metric_id);
CREATE INDEX IF NOT EXISTS idx_kpi_targets_period ON kpi_targets(period);
CREATE INDEX IF NOT EXISTS idx_kpi_targets_tenant ON kpi_targets(tenant_id);
