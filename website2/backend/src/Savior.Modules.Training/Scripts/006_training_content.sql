-- Savior.Modules.Training — training content (SCORM, xAPI, AICC, HTML5, video, PDF)
CREATE TABLE IF NOT EXISTS training_content (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    program_id UUID NOT NULL REFERENCES training_programs(id) ON DELETE CASCADE,
    parent_content_id UUID REFERENCES training_content(id) ON DELETE CASCADE,
    title TEXT NOT NULL,
    description TEXT,
    content_type TEXT NOT NULL CHECK (content_type IN ('SCORM_12', 'SCORM_2004', 'XAPI', 'AICC', 'HTML5', 'VIDEO_HLS', 'PDF', 'SLIDE_DECK', 'DOCUMENT', 'LINK')),
    version TEXT NOT NULL DEFAULT '1.0',
    locale TEXT NOT NULL DEFAULT 'en-US',
    source_url TEXT,
    storage_path TEXT,
    manifest_data JSONB,
    launch_url TEXT,
    completion_threshold INTEGER DEFAULT 80,
    max_attempts INTEGER DEFAULT 3,
    duration_minutes INTEGER,
    is_active BOOLEAN NOT NULL DEFAULT true,
    is_required BOOLEAN NOT NULL DEFAULT true,
    sort_order INTEGER NOT NULL DEFAULT 0,
    prerequisites JSONB DEFAULT '[]'::jsonb,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_id TEXT,
    updated_date TIMESTAMPTZ,
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,
    deleted_at TIMESTAMPTZ
);

CREATE INDEX IF NOT EXISTS idx_training_content_tenant ON training_content(tenant_id);
CREATE INDEX IF NOT EXISTS idx_training_content_program ON training_content(program_id);
CREATE INDEX IF NOT EXISTS idx_training_content_parent ON training_content(parent_content_id);
CREATE INDEX IF NOT EXISTS idx_training_content_type ON training_content(content_type);
CREATE INDEX IF NOT EXISTS idx_training_content_version ON training_content(program_id, version);
CREATE INDEX IF NOT EXISTS idx_training_content_deleted ON training_content(deleted_at);
CREATE UNIQUE INDEX IF NOT EXISTS uq_training_content_program_version_locale
    ON training_content(program_id, version, locale) WHERE deleted_at IS NULL;