-- Savior.Modules.Recruitment — candidate/HR documents per application.
-- NOTE: file_data_url stores the uploaded file as a data URL (same convention the
-- frontend already uses). For production scale, move payloads to object storage
-- (S3/Azure Blob) and keep only the URI in file_data_url.
CREATE TABLE IF NOT EXISTS recruitment_documents (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    application_id UUID NOT NULL REFERENCES recruitment_applications(id) ON DELETE CASCADE,
    doc_category TEXT NOT NULL DEFAULT 'other',
    title TEXT NOT NULL DEFAULT '',
    file_name TEXT NOT NULL DEFAULT '',
    mime_type TEXT NOT NULL DEFAULT '',
    file_size_bytes BIGINT NOT NULL DEFAULT 0,
    file_data_url TEXT NOT NULL DEFAULT '',
    notes TEXT NOT NULL DEFAULT '',
    uploaded_by TEXT,
    uploaded_by_type TEXT NOT NULL DEFAULT 'candidate' CHECK (uploaded_by_type IN ('candidate','hr','system')),
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    updated_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,
    deleted_at TIMESTAMPTZ
);

CREATE INDEX IF NOT EXISTS idx_recruitment_documents_application ON recruitment_documents(application_id);
CREATE INDEX IF NOT EXISTS idx_recruitment_documents_category ON recruitment_documents(doc_category);
CREATE INDEX IF NOT EXISTS idx_recruitment_documents_tenant ON recruitment_documents(tenant_id);
CREATE INDEX IF NOT EXISTS idx_recruitment_documents_deleted ON recruitment_documents(deleted_at);
