-- Savior.Modules.Training — gamification (badges, points, leaderboards)
CREATE TABLE IF NOT EXISTS training_badges (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    code TEXT NOT NULL,
    name TEXT NOT NULL,
    description TEXT,
    icon_url TEXT,
    image_url TEXT,
    badge_type TEXT NOT NULL DEFAULT 'achievement' CHECK (badge_type IN ('achievement', 'milestone', 'certification', 'participation', 'special', 'rank')),
    criteria JSONB NOT NULL DEFAULT '{}'::jsonb,
    points_reward INTEGER DEFAULT 0,
    is_active BOOLEAN NOT NULL DEFAULT true,
    is_secret BOOLEAN NOT NULL DEFAULT false,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_id TEXT,
    updated_date TIMESTAMPTZ,
    created_at TEXT NOT NULL,
    updated_at TIMESTAMPTZ,
    deleted_at TIMESTAMPTZ
);

CREATE UNIQUE INDEX IF NOT EXISTS uq_training_badges_tenant_code
    ON training_badges(tenant_id, lower(code)) WHERE deleted_at IS NULL;
CREATE INDEX IF NOT EXISTS idx_training_badges_tenant ON training_badges(tenant_id);
CREATE INDEX IF NOT EXISTS idx_training_badges_type ON training_badges(badge_type);
CREATE INDEX IF NOT EXISTS idx_training_badges_deleted ON training_badges(deleted_at);

-- User badges
CREATE TABLE IF NOT EXISTS training_user_badges (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id TEXT NOT NULL,
    badge_id UUID NOT NULL REFERENCES training_badges(id) ON DELETE CASCADE,
    earned_at TIMESTAMPTZ NOT NULL DEFAULT now(),
    earned_through JSONB DEFAULT '{}'::jsonb,
    is_displayed BOOLEAN NOT NULL DEFAULT true,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_id TEXT,
    updated_date TIMESTAMPTZ,
    created_at TEXT NOT NULL,
    updated_at TIMESTAMPTZ,
    deleted_at TIMESTAMPTZ
);

CREATE UNIQUE INDEX IF NOT EXISTS uq_training_user_badges_user_badge
    ON training_user_badges(user_id, badge_id) WHERE deleted_at IS NULL;
CREATE INDEX IF NOT EXISTS idx_training_user_badges_tenant ON training_user_badges(tenant_id);
CREATE INDEX IF NOT EXISTS idx_training_user_badges_user ON training_user_badges(user_id);
CREATE INDEX IF NOT EXISTS idx_training_user_badges_deleted ON training_user_badges(deleted_at);

-- Points and leaderboards
CREATE TABLE IF NOT EXISTS training_user_points (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id TEXT NOT NULL,
    points INTEGER NOT NULL DEFAULT 0,
    lifetime_points INTEGER NOT NULL DEFAULT 0,
    current_rank INTEGER,
    last_calculated_at TIMESTAMPTZ NOT NULL DEFAULT now(),
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_id TEXT,
    updated_date TIMESTAMPTZ,
    created_at TEXT NOT NULL,
    updated_at TIMESTAMPTZ,
    deleted_at TIMESTAMPTZ
);

CREATE UNIQUE INDEX IF NOT EXISTS uq_training_user_points_user
    ON training_user_points(user_id, tenant_id) WHERE deleted_at IS NULL;
CREATE INDEX IF NOT EXISTS idx_training_user_points_tenant ON training_user_points(tenant_id);
CREATE INDEX IF NOT EXISTS idx_training_user_points_rank ON training_user_points(current_rank);
CREATE INDEX IF NOT EXISTS idx_training_user_points_deleted ON training_user_points(deleted_at);

-- Point transactions
CREATE TABLE IF NOT EXISTS training_point_transactions (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id TEXT NOT NULL,
    badge_id UUID REFERENCES training_badges(id) ON DELETE SET NULL,
    enrollment_id UUID REFERENCES training_enrollments(id) ON DELETE SET NULL,
    assessment_attempt_id UUID REFERENCES training_assessment_attempts(id) ON DELETE SET NULL,
    ilt_registration_id UUID REFERENCES training_ilt_registrations(id) ON DELETE SET NULL,
    transaction_type TEXT NOT NULL CHECK (transaction_type IN ('earned', 'spent', 'bonus', 'penalty', 'adjustment', 'expired')),
    points INTEGER NOT NULL,
    description TEXT,
    reference_id TEXT,
    reference_type TEXT,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS idx_training_point_transactions_tenant ON training_point_transactions(tenant_id);
CREATE INDEX IF NOT EXISTS idx_training_point_transactions_user ON training_point_transactions(user_id);
CREATE INDEX IF NOT EXISTS idx_training_point_transactions_type ON training_point_transactions(transaction_type);

-- Leaderboards
CREATE TABLE IF NOT EXISTS training_leaderboards (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    code TEXT NOT NULL,
    name TEXT NOT NULL,
    description TEXT,
    leaderboard_type TEXT NOT NULL DEFAULT 'global' CHECK (leaderboard_type IN ('global', 'department', 'team', 'course', 'learning_path', 'custom')),
    scope_filter JSONB DEFAULT '{}'::jsonb,
    period_type TEXT NOT NULL DEFAULT 'all_time' CHECK (period_type IN ('daily', 'weekly', 'monthly', 'quarterly', 'yearly', 'all_time', 'custom')),
    period_start DATE,
    period_end DATE,
    metric TEXT NOT NULL DEFAULT 'points' CHECK (metric IN ('points', 'courses_completed', 'hours_learned', 'badges_earned', 'assessments_passed')),
    is_active BOOLEAN NOT NULL DEFAULT true,
    refresh_schedule TEXT,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_id TEXT,
    updated_date TIMESTAMPTZ,
    created_at TEXT NOT NULL,
    updated_at TIMESTAMPTZ,
    deleted_at TIMESTAMPTZ
);

CREATE UNIQUE INDEX IF NOT EXISTS uq_training_leaderboards_tenant_code
    ON training_leaderboards(tenant_id, lower(code)) WHERE deleted_at IS NULL;
CREATE INDEX IF NOT EXISTS idx_training_leaderboards_tenant ON training_leaderboards(tenant_id);
CREATE INDEX IF NOT EXISTS idx_training_leaderboards_deleted ON training_leaderboards(deleted_at);

-- Leaderboard entries
CREATE TABLE IF NOT EXISTS training_leaderboard_entries (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    leaderboard_id UUID NOT NULL REFERENCES training_leaderboards(id) ON DELETE CASCADE,
    user_id TEXT NOT NULL,
    rank INTEGER NOT NULL,
    score DECIMAL(12,2) NOT NULL,
    previous_rank INTEGER,
    calculated_at TIMESTAMPTZ NOT NULL DEFAULT now(),
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE UNIQUE INDEX IF NOT EXISTS uq_training_leaderboard_entries_board_user
    ON training_leaderboard_entries(leaderboard_id, user_id);
CREATE INDEX IF NOT EXISTS idx_training_leaderboard_entries_board ON training_leaderboard_entries(leaderboard_id);
CREATE INDEX IF NOT EXISTS idx_training_leaderboard_entries_rank ON training_leaderboard_entries(rank);