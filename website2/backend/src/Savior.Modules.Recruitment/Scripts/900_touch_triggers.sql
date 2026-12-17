-- Savior.Modules.Recruitment — functions & triggers.
-- Pipeline tables carry both updated_date (TIMESTAMPTZ) and legacy updated_at
-- (TEXT, RFC3339 UTC). recruitment_stage_history / recruitment_resignations
-- have no updated columns and intentionally get no trigger.

CREATE OR REPLACE FUNCTION recruitment_touch_updated_at() RETURNS trigger
LANGUAGE plpgsql AS $$
BEGIN
    NEW.updated_date := now();
    NEW.updated_at := to_char(now() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"');
    RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS trg_job_posts_touch ON job_posts;
CREATE TRIGGER trg_job_posts_touch
    BEFORE UPDATE ON job_posts
    FOR EACH ROW EXECUTE FUNCTION recruitment_touch_updated_at();

DROP TRIGGER IF EXISTS trg_recruitment_applications_touch ON recruitment_applications;
CREATE TRIGGER trg_recruitment_applications_touch
    BEFORE UPDATE ON recruitment_applications
    FOR EACH ROW EXECUTE FUNCTION recruitment_touch_updated_at();

DROP TRIGGER IF EXISTS trg_recruitment_interviews_touch ON recruitment_interviews;
CREATE TRIGGER trg_recruitment_interviews_touch
    BEFORE UPDATE ON recruitment_interviews
    FOR EACH ROW EXECUTE FUNCTION recruitment_touch_updated_at();

DROP TRIGGER IF EXISTS trg_recruitment_offers_touch ON recruitment_offers;
CREATE TRIGGER trg_recruitment_offers_touch
    BEFORE UPDATE ON recruitment_offers
    FOR EACH ROW EXECUTE FUNCTION recruitment_touch_updated_at();

DROP TRIGGER IF EXISTS trg_recruitment_documents_touch ON recruitment_documents;
CREATE TRIGGER trg_recruitment_documents_touch
    BEFORE UPDATE ON recruitment_documents
    FOR EACH ROW EXECUTE FUNCTION recruitment_touch_updated_at();
