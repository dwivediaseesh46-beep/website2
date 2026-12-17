-- Savior.Modules.Leadership — functions & triggers.
-- leadership_team carries only the legacy updated_at (TEXT, RFC3339 UTC).

CREATE OR REPLACE FUNCTION leadership_touch_updated_at() RETURNS trigger
LANGUAGE plpgsql AS $$
BEGIN
    NEW.updated_at := to_char(now() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"');
    RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS trg_leadership_team_touch ON leadership_team;
CREATE TRIGGER trg_leadership_team_touch
    BEFORE UPDATE ON leadership_team
    FOR EACH ROW EXECUTE FUNCTION leadership_touch_updated_at();
