-- Savior.Modules.Training — ILT and Virtual Classroom scheduling
CREATE TABLE IF NOT EXISTS training_ilt_sessions (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    program_id UUID NOT NULL REFERENCES training_programs(id) ON DELETE CASCADE,
    title TEXT NOT NULL,
    description TEXT,
    session_type TEXT NOT NULL DEFAULT 'classroom' CHECK (session_type IN ('classroom', 'virtual', 'hybrid')),
    trainer_id UUID REFERENCES training_trainers(id) ON DELETE SET NULL,
    external_trainer_name TEXT,
    external_trainer_email TEXT,
    external_trainer_phone TEXT,
    venue_id UUID REFERENCES training_venues(id) ON DELETE SET NULL,
    virtual_meeting_url TEXT,
    virtual_meeting_provider TEXT CHECK (virtual_meeting_provider IN ('teams', 'zoom', 'meet', 'webex', 'custom')),
    virtual_meeting_id TEXT,
    virtual_meeting_password TEXT,
    scheduled_start TIMESTAMPTZ NOT NULL,
    scheduled_end TIMESTAMPTZ NOT NULL,
    timezone TEXT NOT NULL DEFAULT 'UTC',
    max_capacity INTEGER NOT NULL DEFAULT 30,
    waitlist_enabled BOOLEAN NOT NULL DEFAULT true,
    waitlist_capacity INTEGER DEFAULT 10,
    check_in_method TEXT DEFAULT 'qr' CHECK (check_in_method IN ('qr', 'biometric', 'manual', 'auto_virtual')),
    requires_approval BOOLEAN NOT NULL DEFAULT false,
    approval_workflow_id UUID REFERENCES training_approval_workflows(id) ON DELETE SET NULL,
    cost_per_attendee DECIMAL(10,2) DEFAULT 0,
    budget_code TEXT,
    status TEXT NOT NULL DEFAULT 'scheduled' CHECK (status IN ('draft', 'scheduled', 'open', 'full', 'in_progress', 'completed', 'cancelled', 'postponed')),
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_id TEXT,
    updated_date TIMESTAMPTZ,
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,
    deleted_at TIMESTAMPTZ
);

CREATE INDEX IF NOT EXISTS idx_training_ilt_sessions_tenant ON training_ilt_sessions(tenant_id);
CREATE INDEX IF NOT EXISTS idx_training_ilt_sessions_program ON training_ilt_sessions(program_id);
CREATE INDEX IF NOT EXISTS idx_training_ilt_sessions_trainer ON training_ilt_sessions(trainer_id);
CREATE INDEX IF NOT EXISTS idx_training_ilt_sessions_venue ON training_ilt_sessions(venue_id);
CREATE INDEX IF NOT EXISTS idx_training_ilt_sessions_scheduled ON training_ilt_sessions(scheduled_start);
CREATE INDEX IF NOT EXISTS idx_training_ilt_sessions_status ON training_ilt_sessions(status);
CREATE INDEX IF NOT EXISTS idx_training_ilt_sessions_deleted ON training_ilt_sessions(deleted_at);

-- Venues for classroom training
CREATE TABLE IF NOT EXISTS training_venues (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    code TEXT NOT NULL,
    name TEXT NOT NULL,
    address TEXT,
    city TEXT,
    state TEXT,
    country TEXT,
    postal_code TEXT,
    capacity INTEGER NOT NULL DEFAULT 30,
    facilities JSONB DEFAULT '[]'::jsonb,
    location_coords POINT,
    is_active BOOLEAN NOT NULL DEFAULT true,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_id TEXT,
    updated_date TIMESTAMPTZ,
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,
    deleted_at TIMESTAMPTZ
);

CREATE UNIQUE INDEX IF NOT EXISTS uq_training_venues_tenant_code
    ON training_venues(tenant_id, lower(code)) WHERE deleted_at IS NULL;
CREATE INDEX IF NOT EXISTS idx_training_venues_tenant ON training_venues(tenant_id);
CREATE INDEX IF NOT EXISTS idx_training_venues_deleted ON training_venues(deleted_at);

-- Trainers (internal and external)
CREATE TABLE IF NOT EXISTS training_trainers (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id TEXT,
    employee_id TEXT,
    first_name TEXT NOT NULL,
    last_name TEXT NOT NULL,
    email TEXT,
    phone TEXT,
    department TEXT,
    designation TEXT,
    expertise_areas TEXT[],
    certifications JSONB DEFAULT '[]'::jsonb,
    hourly_rate DECIMAL(10,2),
    currency TEXT DEFAULT 'INR',
    is_internal BOOLEAN NOT NULL DEFAULT true,
    is_active BOOLEAN NOT NULL DEFAULT true,
    rating DECIMAL(3,2) DEFAULT 0,
    total_sessions INTEGER DEFAULT 0,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_id TEXT,
    updated_date TIMESTAMPTZ,
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,
    deleted_at TIMESTAMPTZ
);

CREATE INDEX IF NOT EXISTS idx_training_trainers_tenant ON training_trainers(tenant_id);
CREATE INDEX IF NOT EXISTS idx_training_trainers_user ON training_trainers(user_id);
CREATE INDEX IF NOT EXISTS idx_training_trainers_expertise ON training_trainers USING GIN(expertise_areas);
CREATE INDEX IF NOT EXISTS idx_training_trainers_deleted ON training_trainers(deleted_at);

-- ILT Session registrations
CREATE TABLE IF NOT EXISTS training_ilt_registrations (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    ilt_session_id UUID NOT NULL REFERENCES training_ilt_sessions(id) ON DELETE CASCADE,
    user_id TEXT NOT NULL,
    candidate_name TEXT NOT NULL,
    candidate_email TEXT,
    status TEXT NOT NULL DEFAULT 'registered' CHECK (status IN ('registered', 'waitlisted', 'approved', 'rejected', 'attended', 'no_show', 'cancelled', 'completed')),
    registered_at TIMESTAMPTZ NOT NULL DEFAULT now(),
    approved_at TIMESTAMPTZ,
    approved_by TEXT,
    checked_in_at TIMESTAMPTZ,
    checked_out_at TIMESTAMPTZ,
    attendance_status TEXT DEFAULT 'pending' CHECK (attendance_status IN ('pending', 'present', 'absent', 'partial', 'excused')),
    feedback_rating INTEGER CHECK (feedback_rating BETWEEN 1 AND 5),
    feedback_comments TEXT,
    nomination_id UUID REFERENCES training_nominations(id) ON DELETE SET NULL,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_id TEXT,
    updated_date TIMESTAMPTZ,
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,
    deleted_at TIMESTAMPTZ
);

CREATE UNIQUE INDEX IF NOT EXISTS uq_training_ilt_registrations_session_user
    ON training_ilt_registrations(ilt_session_id, user_id) WHERE deleted_at IS NULL;
CREATE INDEX IF NOT EXISTS idx_training_ilt_registrations_tenant ON training_ilt_registrations(tenant_id);
CREATE INDEX IF NOT EXISTS idx_training_ilt_registrations_session ON training_ilt_registrations(ilt_session_id);
CREATE INDEX IF NOT EXISTS idx_training_ilt_registrations_user ON training_ilt_registrations(user_id);
CREATE INDEX IF NOT EXISTS idx_training_ilt_registrations_status ON training_ilt_registrations(status);
CREATE INDEX IF NOT EXISTS idx_training_ilt_registrations_deleted ON training_ilt_registrations(deleted_at);

-- Attendance tracking (QR check-in, virtual sync)
CREATE TABLE IF NOT EXISTS training_attendance_logs (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    registration_id UUID NOT NULL REFERENCES training_ilt_registrations(id) ON DELETE CASCADE,
    ilt_session_id UUID NOT NULL REFERENCES training_ilt_sessions(id) ON DELETE CASCADE,
    user_id TEXT NOT NULL,
    check_in_time TIMESTAMPTZ,
    check_out_time TIMESTAMPTZ,
    check_in_method TEXT CHECK (check_in_method IN ('qr', 'biometric', 'manual', 'auto_virtual', 'geofence')),
    location_data JSONB,
    device_info JSONB,
    ip_address INET,
    duration_minutes INTEGER,
    is_verified BOOLEAN NOT NULL DEFAULT false,
    verified_by TEXT,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS idx_training_attendance_logs_tenant ON training_attendance_logs(tenant_id);
CREATE INDEX IF NOT EXISTS idx_training_attendance_logs_registration ON training_attendance_logs(registration_id);
CREATE INDEX IF NOT EXISTS idx_training_attendance_logs_session ON training_attendance_logs(ilt_session_id);
CREATE INDEX IF NOT EXISTS idx_training_attendance_logs_user ON training_attendance_logs(user_id);