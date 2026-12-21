-- Savior.Modules.Identity — functions & triggers (this module's DB objects live
-- in this module's Scripts folder; keep it that way).
-- users has an updated_date (TIMESTAMPTZ) but no legacy updated_at text column.

CREATE OR REPLACE FUNCTION identity_touch_updated_at() RETURNS trigger
LANGUAGE plpgsql AS $$
BEGIN
    NEW.updated_date := now();
    RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS trg_users_touch ON users;
CREATE TRIGGER trg_users_touch
    BEFORE UPDATE ON users
    FOR EACH ROW EXECUTE FUNCTION identity_touch_updated_at();
