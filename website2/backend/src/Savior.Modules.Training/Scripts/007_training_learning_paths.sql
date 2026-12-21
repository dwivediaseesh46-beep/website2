-- Savior.Modules.Training — learning paths (curriculum with prerequisites, drip scheduling)
CREATE TABLE IF NOT EXISTS training_learning_paths (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    code TEXT NOT NULL,
    title TEXT NOT NULL,
    description TEXT,
    category TEXT,
    is_active BOOLEAN NOT NULL DEFAULT true,
    is_published BOOLEAN NOT NULL DEFAULT true,
    drip_schedule JSONB DEFAULT '{}'::jsonb,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_id TEXT,
    updated_date TIMESTAMPTZ,
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,
    deleted_at TIMESTAMPTZ
);

CREATE UNIQUE INDEX IF NOT EXISTS uq_training_learning_paths_tenant_code
    ON training_learning_paths(tenant_id, lower(code)) WHERE deleted_at IS NULL;
CREATE INDEX IF NOT EXISTS idx_training_learning_paths_tenant ON training_learning_paths(tenant_id);
CREATE INDEX IF NOT EXISTS idx_training_learning_paths_published ON training_learning_paths(is_published) WHERE deleted_at IS NULL;

-- Learning path items (content/modules with prerequisites and scheduling)
CREATE TABLE IF NOT EXISTS training_learning_path_items (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    learning_path_id UUID NOT NULL REFERENCES training_learning_paths(id) ON DELETE CASCADE,
    content_id UUID REFERENCES training_content(id) ON DELETE SET NULL,
    program_id UUID REFERENCES training_programs(id) ON DELETE SET NULL,
    title TEXT NOT NULL,
    description TEXT,
    item_type TEXT NOT NULL CHECK (item_type IN ('CONTENT', 'PROGRAM', 'ASSESSMENT', 'MILESTONE')),
    is_required BOOLEAN NOT NULL DEFAULT true,
    sort_order INTEGER NOT NULL DEFAULT 0,
    unlock_after_days INTEGER,
    unlock_after_item_id UUID REFERENCES training_learning_path_items(id) ON DELETE SET NULL,
    prerequisites JSONB DEFAULT '[]'::jsonb,
    drip_date DATE,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_id TEXT,
    updated_date TIMESTAMPTZ,
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,
    deleted_at TIMESTAMPTZ
);

CREATE INDEX IF NOT EXISTS idx_training_learning_path_items_path ON training_learning_path_items(learning_path_id);
CREATE INDEX IF NOT EXISTS idx_training_learning_path_items_content ON training_learning_path_items(content_id);
CREATE INDEX IF NOT EXISTS idx_training_learning_path_items_program ON training_learning_path_items(program_id);
CREATE INDEX IF NOT EXISTS idx_training_learning_path_items_deleted ON training_learning_path_items(deleted_at);

-- User learning path progress
CREATE TABLE IF NOT EXISTS training_user_learning_paths (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id TEXT NOT NULL,
    learning_path_id UUID NOT NULL REFERENCES training_learning_paths(id) ON DELETE CASCADE,
    status TEXT NOT NULL DEFAULT 'not_started' CHECK (status IN ('not_started', 'in_progress', 'completed', 'expired', 'dropped')),
    enrolled_at TIMESTAMPTZ NOT NULL DEFAULT now(),
    started_at TIMESTAMPTZ,
    completed_at TIMESTAMPTZ,
    expires_at TIMESTAMPTZ,
    current_item_id UUID REFERENCES training_learning_path_items(id) ON DELETE SET NULL,
    progress_percent DECIMAL(5,2) DEFAULT 0,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_id TEXT,
    updated_date TIMESTAMPTZ,
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,
    deleted_at TIMESTAMPTZ
);

CREATE UNIQUE INDEX IF NOT EXISTS uq_training_user_learning_paths_user_path
    ON training_user_learning_paths(user_id, learning_path_id) WHERE deleted_at IS NULL;
CREATE INDEX IF NOT EXISTS idx_training_user_learning_paths_tenant ON training_user_learning_paths(tenant_id);
CREATE INDEX IF NOT EXISTS idx_training_user_learning_paths_user ON training_user_learning_paths(user_id);
CREATE INDEX IF NOT EXISTS idx_training_user_learning_paths_status ON training_user_learning_paths(status);
CREATE INDEX IF NOT EXISTS idx_training_user_learning_paths_deleted ON training_user_learning_paths(deleted_at);

-- User learning path item progress
CREATE TABLE IF NOT EXISTS training_user_learning_path_items (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    user_learning_path_id UUID NOT NULL REFERENCES training_user_learning_paths(id) ON DELETE CASCADE,
    learning_path_item_id UUID NOT NULL REFERENCES training_learning_path_items(id) ON DELETE CASCADE,
    status TEXT NOT NULL DEFAULT 'locked' CHECK (status IN ('locked', 'available', 'in_progress', 'completed', 'failed', 'skipped')),
    started_at TIMESTAMPTZ,
    completed_at TIMESTAMPTZ,
    score DECIMAL(5,2),
    attempt_count INTEGER DEFAULT 0,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_id TEXT,
    updated_date TIMESTAMPTZ,
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,
    deleted_at TIMESTAMPTZ
);

CREATE UNIQUE INDEX IF NOT EXISTS uq_training_user_lp_items_user_item
    ON training_user_learning_path_items(user_learning_path_id, learning_path_item_id) WHERE deleted_at IS NULL;
CREATE INDEX IF NOT EXISTS idx_training_user_lp_items_tenant ON training_user_learning_path_items(tenant_id);
CREATE INDEX IF NOT EXISTS idx_training_user_lp_items_status ON training_user_learning_path_items(status);