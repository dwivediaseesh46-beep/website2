-- Savior.Modules.Kpi — functions & triggers.
-- kpi_metrics carries both updated_date (TIMESTAMPTZ) and legacy updated_at
-- (TEXT, RFC3339 UTC). kpi_targets / kpi_results have no updated columns and
-- intentionally get no trigger.

CREATE OR REPLACE FUNCTION kpi_touch_updated_at() RETURNS trigger
LANGUAGE plpgsql AS $$
BEGIN
    NEW.updated_date := now();
    NEW.updated_at := to_char(now() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"');
    RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS trg_kpi_metrics_touch ON kpi_metrics;
CREATE TRIGGER trg_kpi_metrics_touch
    BEFORE UPDATE ON kpi_metrics
    FOR EACH ROW EXECUTE FUNCTION kpi_touch_updated_at();
