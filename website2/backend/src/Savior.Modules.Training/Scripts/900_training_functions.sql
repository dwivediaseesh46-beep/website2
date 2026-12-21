-- Savior.Modules.Training — functions.
-- training_next_certificate_no()  -> next certificate serial (CERT-YYYYMMDD-####)
-- training_enrollment_stats(p_training_id) -> per-program enrollment rollup
-- training_compute_achievement(rating) -> star-band label

CREATE OR REPLACE FUNCTION training_next_certificate_no()
RETURNS TEXT
LANGUAGE plpgsql AS $$
DECLARE
    v_prefix TEXT;
    v_seq INT;
BEGIN
    v_prefix := 'CERT-' || to_char(now() AT TIME ZONE 'utc', 'YYYYMMDD');
    SELECT COALESCE(MAX(CAST(split_part(certificate_no, '-', 3) AS INT)), 0) + 1
    INTO v_seq
    FROM training_certificates
    WHERE certificate_no LIKE v_prefix || '-%';
    RETURN v_prefix || '-' || lpad(v_seq::TEXT, 4, '0');
END;
$$;

CREATE OR REPLACE FUNCTION training_enrollment_stats(p_training_id UUID)
RETURNS TABLE (
    enrolled_count INT,
    completed_count INT,
    in_progress_count INT,
    dropped_count INT
)
LANGUAGE plpgsql AS $$
BEGIN
    RETURN QUERY
    SELECT
        COUNT(*) FILTER (WHERE status = 'enrolled')::INT,
        COUNT(*) FILTER (WHERE status = 'completed')::INT,
        COUNT(*) FILTER (WHERE status = 'in_progress')::INT,
        COUNT(*) FILTER (WHERE status = 'dropped')::INT
    FROM training_enrollments
    WHERE training_id = p_training_id;
END;
$$;

CREATE OR REPLACE FUNCTION training_compute_achievement(p_rating INTEGER)
RETURNS TEXT
LANGUAGE plpgsql AS $$
BEGIN
    IF p_rating IS NULL THEN RETURN 'not_rated'; END IF;
    IF p_rating >= 5 THEN RETURN 'excellent';
    ELSIF p_rating >= 4 THEN RETURN 'good';
    ELSIF p_rating >= 3 THEN RETURN 'satisfactory';
    ELSIF p_rating >= 2 THEN RETURN 'needs_improvement';
    ELSE RETURN 'poor';
    END IF;
END;
$$;
