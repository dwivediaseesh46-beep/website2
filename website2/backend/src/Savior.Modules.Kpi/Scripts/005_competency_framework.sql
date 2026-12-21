-- Savior.Modules.Kpi - Competency frameworks, competencies and competency levels
CREATE TABLE IF NOT EXISTS competency_frameworks (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    code TEXT NOT NULL,
    name TEXT NOT NULL,
    description TEXT NOT NULL DEFAULT '',
    version TEXT NOT NULL DEFAULT '1.0',
    is_default BOOLEAN NOT NULL DEFAULT false,
    is_active BOOLEAN NOT NULL DEFAULT true,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    updated_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,
    deleted_at TIMESTAMPTZ
);

CREATE INDEX IF NOT EXISTS idx_competency_frameworks_code ON competency_frameworks(lower(code));
CREATE INDEX IF NOT EXISTS idx_competency_frameworks_tenant ON competency_frameworks(tenant_id);
CREATE INDEX IF NOT EXISTS idx_competency_frameworks_deleted ON competency_frameworks(deleted_at);

CREATE TABLE IF NOT EXISTS competencies (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    framework_id UUID NOT NULL REFERENCES competency_frameworks(id) ON DELETE CASCADE,
    parent_id UUID REFERENCES competencies(id) ON DELETE SET NULL,
    code TEXT NOT NULL,
    name TEXT NOT NULL,
    description TEXT NOT NULL DEFAULT '',
    category TEXT NOT NULL DEFAULT '',
    weight NUMERIC(5,2) NOT NULL DEFAULT 1.0,
    level INTEGER NOT NULL DEFAULT 1,
    sort_order INTEGER NOT NULL DEFAULT 0,
    is_active BOOLEAN NOT NULL DEFAULT true,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS idx_competencies_framework ON competencies(framework_id);
CREATE INDEX IF NOT EXISTS idx_competencies_parent ON competencies(parent_id);
CREATE INDEX IF NOT EXISTS idx_competencies_tenant ON competencies(tenant_id);

CREATE TABLE IF NOT EXISTS competency_levels (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    competency_id UUID NOT NULL REFERENCES competencies(id) ON DELETE CASCADE,
    level INTEGER NOT NULL,
    label TEXT NOT NULL,
    description TEXT NOT NULL DEFAULT '',
    behavioral_indicators TEXT NOT NULL DEFAULT '',
    score_min NUMERIC(5,2) NOT NULL DEFAULT 0,
    score_max NUMERIC(5,2) NOT NULL DEFAULT 5,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS idx_competency_levels_competency ON competency_levels(competency_id);
CREATE INDEX IF NOT EXISTS idx_competency_levels_tenant ON competency_levels(tenant_id);
