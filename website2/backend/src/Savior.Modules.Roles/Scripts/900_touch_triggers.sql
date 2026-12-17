-- Savior.Modules.Roles — functions & triggers.
-- roles carries both updated_date (TIMESTAMPTZ) and legacy updated_at (TEXT,
-- RFC3339 UTC); the trigger keeps both in sync on every UPDATE.

CREATE OR REPLACE FUNCTION roles_touch_updated_at() RETURNS trigger
LANGUAGE plpgsql AS $$
BEGIN
    NEW.updated_date := now();
    NEW.updated_at := to_char(now() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"');
    RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS trg_roles_touch ON roles;
CREATE TRIGGER trg_roles_touch
    BEFORE UPDATE ON roles
    FOR EACH ROW EXECUTE FUNCTION roles_touch_updated_at();
