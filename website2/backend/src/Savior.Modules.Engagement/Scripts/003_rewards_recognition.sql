-- Savior.Modules.Engagement — Rewards catalog, recognitions, points, redemptions, badges
CREATE TABLE IF NOT EXISTS engagement_rewards (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    code TEXT NOT NULL,
    title TEXT NOT NULL,
    description TEXT NOT NULL DEFAULT '',
    category TEXT NOT NULL DEFAULT 'merchandise',
    cost_points INTEGER NOT NULL DEFAULT 0,
    stock_quantity INTEGER NOT NULL DEFAULT 0,
    is_active BOOLEAN NOT NULL DEFAULT true,
    start_date TIMESTAMPTZ,
    end_date TIMESTAMPTZ,
    image_url TEXT NOT NULL DEFAULT '',
    terms TEXT NOT NULL DEFAULT '',
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    updated_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,
    deleted_at TIMESTAMPTZ
);

CREATE INDEX IF NOT EXISTS idx_engagement_rewards_code ON engagement_rewards(lower(code));
CREATE INDEX IF NOT EXISTS idx_engagement_rewards_tenant ON engagement_rewards(tenant_id);
CREATE INDEX IF NOT EXISTS idx_engagement_rewards_category ON engagement_rewards(category);
CREATE INDEX IF NOT EXISTS idx_engagement_rewards_active ON engagement_rewards(is_active);
CREATE INDEX IF NOT EXISTS idx_engagement_rewards_deleted ON engagement_rewards(deleted_at);

CREATE TABLE IF NOT EXISTS engagement_recognitions (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    code TEXT NOT NULL,
    title TEXT NOT NULL,
    message TEXT NOT NULL DEFAULT '',
    recognition_type TEXT NOT NULL DEFAULT 'kudos',
    from_user_id TEXT NOT NULL,
    from_user_name TEXT NOT NULL DEFAULT '',
    to_user_id TEXT NOT NULL,
    to_user_name TEXT NOT NULL DEFAULT '',
    points_awarded INTEGER NOT NULL DEFAULT 0,
    badge_id TEXT,
    visibility TEXT NOT NULL DEFAULT 'public',
    status TEXT NOT NULL DEFAULT 'published',
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS idx_engagement_recognitions_code ON engagement_recognitions(lower(code));
CREATE INDEX IF NOT EXISTS idx_engagement_recognitions_tenant ON engagement_recognitions(tenant_id);
CREATE INDEX IF NOT EXISTS idx_engagement_recognitions_from_user ON engagement_recognitions(from_user_id);
CREATE INDEX IF NOT EXISTS idx_engagement_recognitions_to_user ON engagement_recognitions(to_user_id);
CREATE INDEX IF NOT EXISTS idx_engagement_recognitions_type ON engagement_recognitions(recognition_type);

CREATE TABLE IF NOT EXISTS engagement_user_points (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id TEXT NOT NULL,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    total_points INTEGER NOT NULL DEFAULT 0,
    available_points INTEGER NOT NULL DEFAULT 0,
    lifetime_earned INTEGER NOT NULL DEFAULT 0,
    last_updated TIMESTAMPTZ NOT NULL DEFAULT now(),
    CONSTRAINT engagement_user_points_user_tenant_unique UNIQUE (user_id, tenant_id)
);

CREATE INDEX IF NOT EXISTS idx_engagement_user_points_user ON engagement_user_points(user_id);
CREATE INDEX IF NOT EXISTS idx_engagement_user_points_tenant ON engagement_user_points(tenant_id);

CREATE TABLE IF NOT EXISTS engagement_points_transactions (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id TEXT NOT NULL,
    type TEXT NOT NULL DEFAULT 'earn',
    amount INTEGER NOT NULL DEFAULT 0,
    reference_type TEXT NOT NULL DEFAULT '',
    reference_id TEXT NOT NULL DEFAULT '',
    description TEXT NOT NULL DEFAULT '',
    balance_after INTEGER NOT NULL DEFAULT 0,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_at TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS idx_engagement_points_transactions_user ON engagement_points_transactions(user_id);
CREATE INDEX IF NOT EXISTS idx_engagement_points_transactions_tenant ON engagement_points_transactions(tenant_id);
CREATE INDEX IF NOT EXISTS idx_engagement_points_transactions_type ON engagement_points_transactions(type);
CREATE INDEX IF NOT EXISTS idx_engagement_points_transactions_ref ON engagement_points_transactions(reference_type, reference_id);

CREATE TABLE IF NOT EXISTS engagement_reward_redemptions (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id TEXT NOT NULL,
    reward_id UUID NOT NULL REFERENCES engagement_rewards(id) ON DELETE CASCADE,
    reward_title TEXT NOT NULL DEFAULT '',
    cost_points INTEGER NOT NULL DEFAULT 0,
    status TEXT NOT NULL DEFAULT 'pending',
    approved_by TEXT,
    approved_by_name TEXT NOT NULL DEFAULT '',
    approved_at TIMESTAMPTZ,
    fulfilled_at TIMESTAMPTZ,
    tracking_number TEXT NOT NULL DEFAULT '',
    notes TEXT NOT NULL DEFAULT '',
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS idx_engagement_reward_redemptions_user ON engagement_reward_redemptions(user_id);
CREATE INDEX IF NOT EXISTS idx_engagement_reward_redemptions_reward ON engagement_reward_redemptions(reward_id);
CREATE INDEX IF NOT EXISTS idx_engagement_reward_redemptions_tenant ON engagement_reward_redemptions(tenant_id);
CREATE INDEX IF NOT EXISTS idx_engagement_reward_redemptions_status ON engagement_reward_redemptions(status);

CREATE TABLE IF NOT EXISTS engagement_badges (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    code TEXT NOT NULL,
    name TEXT NOT NULL,
    description TEXT NOT NULL DEFAULT '',
    image_url TEXT NOT NULL DEFAULT '',
    criteria TEXT NOT NULL DEFAULT '',
    points_value INTEGER NOT NULL DEFAULT 0,
    is_active BOOLEAN NOT NULL DEFAULT true,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS idx_engagement_badges_code ON engagement_badges(lower(code));
CREATE INDEX IF NOT EXISTS idx_engagement_badges_tenant ON engagement_badges(tenant_id);
CREATE INDEX IF NOT EXISTS idx_engagement_badges_active ON engagement_badges(is_active);
