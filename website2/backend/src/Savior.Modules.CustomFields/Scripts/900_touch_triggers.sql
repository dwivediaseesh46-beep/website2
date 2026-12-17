-- Savior.Modules.CustomFields — functions & triggers.
-- custom_field_defs carries both updated_date (TIMESTAMPTZ) and legacy
-- updated_at (TEXT, RFC3339 UTC). custom_field_values has no updated columns.

CREATE OR REPLACE FUNCTION custom_fields_touch_updated_at() RETURNS trigger
LANGUAGE plpgsql AS $$
BEGIN
    NEW.updated_date := now();
    NEW.updated_at := to_char(now() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"');
    RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS trg_custom_field_defs_touch ON custom_field_defs;
CREATE TRIGGER trg_custom_field_defs_touch
    BEFORE UPDATE ON custom_field_defs
    FOR EACH ROW EXECUTE FUNCTION custom_fields_touch_updated_at();
