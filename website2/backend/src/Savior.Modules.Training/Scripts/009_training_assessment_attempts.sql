-- Savior.Modules.Training — assessment attempts and proctoring
CREATE TABLE IF NOT EXISTS training_assessment_attempts (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    assessment_id UUID NOT NULL REFERENCES training_assessments(id) ON DELETE CASCADE,
    user_id TEXT NOT NULL,
    enrollment_id UUID REFERENCES training_enrollments(id) ON DELETE SET NULL,
    learning_path_item_id UUID REFERENCES training_learning_path_items(id) ON DELETE SET NULL,
    status TEXT NOT NULL DEFAULT 'in_progress' CHECK (status IN ('in_progress', 'submitted', 'graded', 'passed', 'failed', 'expired', 'abandoned')),
    attempt_number INTEGER NOT NULL DEFAULT 1,
    started_at TIMESTAMPTZ NOT NULL DEFAULT now(),
    submitted_at TIMESTAMPTZ,
    completed_at TIMESTAMPTZ,
    time_spent_seconds INTEGER,
    score DECIMAL(5,2),
    max_score DECIMAL(5,2),
    passed BOOLEAN,
    answers JSONB NOT NULL DEFAULT '{}'::jsonb,
    proctoring_data JSONB DEFAULT '{}'::jsonb,
    tab_switches INTEGER DEFAULT 0,
    focus_loss_count INTEGER DEFAULT 0,
    ip_address INET,
    user_agent TEXT,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_id TEXT,
    updated_date TIMESTAMPTZ,
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,
    deleted_at TIMESTAMPTZ
);

CREATE INDEX IF NOT EXISTS idx_training_assessment_attempts_tenant ON training_assessment_attempts(tenant_id);
CREATE INDEX IF NOT EXISTS idx_training_assessment_attempts_assessment ON training_assessment_attempts(assessment_id);
CREATE INDEX IF NOT EXISTS idx_training_assessment_attempts_user ON training_assessment_attempts(user_id);
CREATE INDEX IF NOT EXISTS idx_training_assessment_attempts_enrollment ON training_assessment_attempts(enrollment_id);
CREATE INDEX IF NOT EXISTS idx_training_assessment_attempts_status ON training_assessment_attempts(status);
CREATE INDEX IF NOT EXISTS idx_training_assessment_attempts_deleted ON training_assessment_attempts(deleted_at);

-- Proctoring events log
CREATE TABLE IF NOT EXISTS training_proctoring_events (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    attempt_id UUID NOT NULL REFERENCES training_assessment_attempts(id) ON DELETE CASCADE,
    event_type TEXT NOT NULL CHECK (event_type IN ('tab_switch', 'focus_loss', 'focus_return', 'fullscreen_exit', 'fullscreen_enter', 'copy_paste', 'right_click', 'devtools_open', 'screenshot_attempt', 'face_absent', 'multiple_faces', 'unauthorized_device', 'network_change')),
    event_data JSONB DEFAULT '{}'::jsonb,
    severity TEXT NOT NULL DEFAULT 'low' CHECK (severity IN ('low', 'medium', 'high', 'critical')),
    timestamp TIMESTAMPTZ NOT NULL DEFAULT now(),
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS idx_training_proctoring_events_attempt ON training_proctoring_events(attempt_id);
CREATE INDEX IF NOT EXISTS idx_training_proctoring_events_type ON training_proctoring_events(event_type);
CREATE INDEX IF NOT EXISTS idx_training_proctoring_events_severity ON training_proctoring_events(severity);