-- Savior.Modules.Kpi — KPI results / achievements
CREATE TABLE IF NOT EXISTS kpi_results (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    metric_id TEXT NOT NULL,
    period TEXT NOT NULL,
    achieved_value NUMERIC(12,2) NOT NULL DEFAULT 0,
    target_value NUMERIC(12,2) NOT NULL DEFAULT 0,
    achievement_percent NUMERIC(5,2) NOT NULL DEFAULT 0,
    status TEXT NOT NULL DEFAULT 'not_started',
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS idx_kpi_results_metric ON kpi_results(metric_id);
CREATE INDEX IF NOT EXISTS idx_kpi_results_period ON kpi_results(period);
CREATE INDEX IF NOT EXISTS idx_kpi_results_tenant ON kpi_results(tenant_id);
