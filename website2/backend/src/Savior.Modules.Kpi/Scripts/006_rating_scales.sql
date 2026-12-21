-- Savior.Modules.Kpi - Rating scales and rating scale levels
CREATE TABLE IF NOT EXISTS rating_scales (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    code TEXT NOT NULL,
    name TEXT NOT NULL,
    description TEXT NOT NULL DEFAULT '',
    min_score NUMERIC(5,2) NOT NULL DEFAULT 1,
    max_score NUMERIC(5,2) NOT NULL DEFAULT 5,
    is_default BOOLEAN NOT NULL DEFAULT false,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS idx_rating_scales_code ON rating_scales(lower(code));
CREATE INDEX IF NOT EXISTS idx_rating_scales_tenant ON rating_scales(tenant_id);

CREATE TABLE IF NOT EXISTS rating_scale_levels (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    scale_id UUID NOT NULL REFERENCES rating_scales(id) ON DELETE CASCADE,
    level INTEGER NOT NULL,
    label TEXT NOT NULL,
    description TEXT NOT NULL DEFAULT '',
    score_value NUMERIC(5,2) NOT NULL DEFAULT 0,
    color TEXT NOT NULL DEFAULT '',
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS idx_rating_scale_levels_scale ON rating_scale_levels(scale_id);
CREATE INDEX IF NOT EXISTS idx_rating_scale_levels_tenant ON rating_scale_levels(tenant_id);
