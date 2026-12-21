-- Savior.Modules.Visitors — visitor pass entries with column-level encrypted PII
CREATE EXTENSION IF NOT EXISTS pgcrypto;

CREATE TABLE IF NOT EXISTS visitor_passes (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    visitor_username TEXT NOT NULL,
    full_name TEXT NOT NULL,
    encrypted_email TEXT NOT NULL,
    encrypted_id_number TEXT NOT NULL,
    encrypted_phone TEXT NOT NULL,
    organization TEXT NOT NULL DEFAULT '',
    designation TEXT NOT NULL DEFAULT '',
    id_type TEXT NOT NULL DEFAULT '',
    vehicle_number TEXT NOT NULL DEFAULT '',
    department_to_visit TEXT NOT NULL DEFAULT '',
    purpose_of_visit TEXT NOT NULL DEFAULT '',
    preferred_date TEXT NOT NULL DEFAULT '',
    requested_time TEXT NOT NULL DEFAULT '',
    visit_hours TEXT NOT NULL DEFAULT '',
    host_employee TEXT NOT NULL DEFAULT '',
    notes TEXT NOT NULL DEFAULT '',
    status TEXT NOT NULL DEFAULT 'pending_approval' CHECK (status IN ('pending_approval','approved_awaiting_submission','confirmed','rejected')),
    approved_by TEXT NOT NULL DEFAULT '',
    requested_at TEXT NOT NULL,
    approved_at TEXT,
    confirmed_at TEXT,
    photo_data_url TEXT,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_id TEXT,
    updated_date TIMESTAMPTZ NOT NULL DEFAULT now()
);

-- Indexes for tenant-scoped queries
CREATE INDEX IF NOT EXISTS idx_visitor_passes_tenant ON visitor_passes(tenant_id);
CREATE INDEX IF NOT EXISTS idx_visitor_passes_status ON visitor_passes(status);
CREATE INDEX IF NOT EXISTS idx_visitor_passes_requested_at ON visitor_passes(requested_at);
