-- Savior.Modules.Training — add audit & soft-delete columns to existing tables
-- Ensures every table has created_id/created_date, updated_id/updated_at, deleted_at

-- training_enrollments
ALTER TABLE training_enrollments
    ADD COLUMN IF NOT EXISTS created_id TEXT,
    ADD COLUMN IF NOT EXISTS updated_id TEXT,
    ADD COLUMN IF NOT EXISTS created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    ADD COLUMN IF NOT EXISTS updated_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMPTZ;

-- training_sessions
ALTER TABLE training_sessions
    ADD COLUMN IF NOT EXISTS created_id TEXT,
    ADD COLUMN IF NOT EXISTS updated_id TEXT,
    ADD COLUMN IF NOT EXISTS created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    ADD COLUMN IF NOT EXISTS updated_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMPTZ;

-- training_feedback
ALTER TABLE training_feedback
    ADD COLUMN IF NOT EXISTS created_id TEXT,
    ADD COLUMN IF NOT EXISTS updated_id TEXT,
    ADD COLUMN IF NOT EXISTS created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    ADD COLUMN IF NOT EXISTS updated_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMPTZ;

-- training_certificates
ALTER TABLE training_certificates
    ADD COLUMN IF NOT EXISTS created_id TEXT,
    ADD COLUMN IF NOT EXISTS updated_id TEXT,
    ADD COLUMN IF NOT EXISTS created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    ADD COLUMN IF NOT EXISTS updated_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMPTZ;

-- training_programs (ensure audit columns exist too)
ALTER TABLE training_programs
    ADD COLUMN IF NOT EXISTS created_id TEXT,
    ADD COLUMN IF NOT EXISTS updated_id TEXT,
    ADD COLUMN IF NOT EXISTS created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    ADD COLUMN IF NOT EXISTS updated_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMPTZ;