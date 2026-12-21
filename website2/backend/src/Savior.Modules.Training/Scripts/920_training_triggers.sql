-- Savior.Modules.Training — triggers.
-- trg_training_programs_touch        : keep updated_date / updated_at fresh on program updates
-- trg_training_enrollments_maintain_count : keep training_programs.enrolled_count in sync
-- trg_training_no_duplicate_enrollment   : guard against duplicate active enrollments

CREATE OR REPLACE FUNCTION training_touch_updated_at() RETURNS trigger
LANGUAGE plpgsql AS $$
BEGIN
    NEW.updated_date := now();
    NEW.updated_at := to_char(now() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"');
    RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS trg_training_programs_touch ON training_programs;
CREATE TRIGGER trg_training_programs_touch
    BEFORE UPDATE ON training_programs
    FOR EACH ROW EXECUTE FUNCTION training_touch_updated_at();

CREATE OR REPLACE FUNCTION training_maintain_enrolled_count() RETURNS trigger
LANGUAGE plpgsql AS $$
BEGIN
    UPDATE training_programs
    SET enrolled_count = (
        SELECT COUNT(*) FROM training_enrollments e
        WHERE e.training_id = NEW.training_id AND e.status <> 'dropped'
    ),
        updated_date = now(),
        updated_at = to_char(now() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"')
    WHERE id = NEW.training_id;
    RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS trg_training_enrollments_maintain_count ON training_enrollments;
CREATE TRIGGER trg_training_enrollments_maintain_count
    AFTER INSERT OR UPDATE OF status ON training_enrollments
    FOR EACH ROW EXECUTE FUNCTION training_maintain_enrolled_count();

CREATE OR REPLACE FUNCTION training_prevent_duplicate_enrollment() RETURNS trigger
LANGUAGE plpgsql AS $$
BEGIN
    IF EXISTS (
        SELECT 1 FROM training_enrollments e
        WHERE e.training_id = NEW.training_id
          AND e.user_id = NEW.user_id
          AND e.status <> 'dropped'
          AND e.id <> NEW.id
    ) THEN
        RAISE EXCEPTION 'user is already enrolled in this training program';
    END IF;
    RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS trg_training_no_duplicate_enrollment ON training_enrollments;
CREATE TRIGGER trg_training_no_duplicate_enrollment
    BEFORE INSERT ON training_enrollments
    FOR EACH ROW EXECUTE FUNCTION training_prevent_duplicate_enrollment();
