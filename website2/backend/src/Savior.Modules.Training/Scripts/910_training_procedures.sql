-- Savior.Modules.Training — stored procedures.
-- sp_training_enroll_user   : enroll a user in a program (validates seats/dup, returns enrollment id)
-- sp_training_mark_complete : mark an enrollment complete with feedback rating/comments

CREATE OR REPLACE PROCEDURE sp_training_enroll_user(
    p_program_id UUID,
    p_user_id TEXT,
    p_candidate_name TEXT,
    OUT p_enrollment_id UUID,
    OUT p_status TEXT,
    OUT p_message TEXT
)
LANGUAGE plpgsql AS $$
DECLARE
    v_seats INT;
    v_enrolled INT;
    v_is_active BOOLEAN;
    v_is_published BOOLEAN;
    v_exists INT;
BEGIN
    p_status := 'error';
    p_message := '';
    p_enrollment_id := NULL;

    SELECT is_active, is_published, seats
    INTO v_is_active, v_is_published, v_seats
    FROM training_programs
    WHERE id = p_program_id AND deleted_at IS NULL;

    IF NOT FOUND THEN
        p_message := 'training program not found';
        RETURN;
    END IF;

    IF NOT v_is_active THEN
        p_message := 'training program is not active';
        RETURN;
    END IF;

    IF NOT v_is_published THEN
        p_message := 'training program is not published';
        RETURN;
    END IF;

    SELECT COUNT(*) INTO v_exists
    FROM training_enrollments
    WHERE training_id = p_program_id AND user_id = p_user_id AND status <> 'dropped';

    IF v_exists > 0 THEN
        p_message := 'user already enrolled in this program';
        RETURN;
    END IF;

    SELECT COUNT(*) INTO v_enrolled
    FROM training_enrollments
    WHERE training_id = p_program_id AND status <> 'dropped';

    IF v_seats > 0 AND v_enrolled >= v_seats THEN
        p_message := 'no seats left for this program';
        RETURN;
    END IF;

    INSERT INTO training_enrollments (training_id, candidate_name, user_id, status, enrolled_at, tenant_id, created_id, created_date)
    VALUES (p_program_id, p_candidate_name, p_user_id, 'enrolled', now(),
            COALESCE((SELECT tenant_id FROM training_programs WHERE id = p_program_id), 'T20261215000001'),
            p_user_id, now())
    RETURNING id INTO p_enrollment_id;

    p_status := 'ok';
    p_message := 'enrolled successfully';
END;
$$;

CREATE OR REPLACE PROCEDURE sp_training_mark_complete(
    p_enrollment_id UUID,
    p_rating INTEGER,
    p_comments TEXT,
    OUT p_status TEXT,
    OUT p_message TEXT
)
LANGUAGE plpgsql AS $$
DECLARE
    v_status TEXT;
BEGIN
    p_status := 'error';
    p_message := '';

    SELECT status INTO v_status
    FROM training_enrollments
    WHERE id = p_enrollment_id;

    IF NOT FOUND THEN
        p_message := 'enrollment not found';
        RETURN;
    END IF;

    IF p_rating IS NOT NULL AND (p_rating < 1 OR p_rating > 5) THEN
        p_message := 'feedback rating must be between 1 and 5';
        RETURN;
    END IF;

    UPDATE training_enrollments
    SET status = 'completed',
        completed_at = now(),
        feedback_rating = COALESCE(p_rating, feedback_rating),
        feedback_comments = COALESCE(p_comments, feedback_comments)
    WHERE id = p_enrollment_id;

    p_status := 'ok';
    p_message := 'training marked complete';
END;
$$;
