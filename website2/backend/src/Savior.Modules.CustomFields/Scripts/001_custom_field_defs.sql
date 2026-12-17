-- Savior.Modules.CustomFields — custom field definitions per form (central data grid)
CREATE TABLE IF NOT EXISTS custom_field_defs (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    label TEXT NOT NULL,
    key TEXT NOT NULL,
    type TEXT NOT NULL DEFAULT 'text' CHECK (type IN ('text','multiline','radio','listbox','file','number','email','photo','signature')),
    required BOOLEAN NOT NULL DEFAULT false,
    options JSONB NOT NULL DEFAULT '[]'::jsonb,
    placeholder TEXT NOT NULL DEFAULT '',
    sort_order INTEGER NOT NULL DEFAULT 10,
    is_active BOOLEAN NOT NULL DEFAULT true,
    target TEXT NOT NULL,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    updated_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,
    deleted_at TIMESTAMPTZ
);

CREATE INDEX IF NOT EXISTS idx_custom_field_defs_target ON custom_field_defs(target);
CREATE INDEX IF NOT EXISTS idx_custom_field_defs_tenant ON custom_field_defs(tenant_id);
CREATE INDEX IF NOT EXISTS idx_custom_field_defs_key ON custom_field_defs(lower(key));
CREATE INDEX IF NOT EXISTS idx_custom_field_defs_deleted ON custom_field_defs(deleted_at);
