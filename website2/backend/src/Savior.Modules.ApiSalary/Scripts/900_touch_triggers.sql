-- Savior.Modules.ApiSalary — functions & triggers.
-- salary_structures carries both updated_date (TIMESTAMPTZ) and legacy
-- updated_at (TEXT, RFC3339 UTC). salary_components / payroll_runs have no
-- updated columns and intentionally get no trigger.

CREATE OR REPLACE FUNCTION salary_touch_updated_at() RETURNS trigger
LANGUAGE plpgsql AS $$
BEGIN
    NEW.updated_date := now();
    NEW.updated_at := to_char(now() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"');
    RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS trg_salary_structures_touch ON salary_structures;
CREATE TRIGGER trg_salary_structures_touch
    BEFORE UPDATE ON salary_structures
    FOR EACH ROW EXECUTE FUNCTION salary_touch_updated_at();
