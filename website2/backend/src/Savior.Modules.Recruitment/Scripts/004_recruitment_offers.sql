-- Savior.Modules.Recruitment — offer letters + candidate confirmation capture
CREATE TABLE IF NOT EXISTS recruitment_offers (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    application_id UUID NOT NULL REFERENCES recruitment_applications(id) ON DELETE CASCADE,
    job_post_id UUID REFERENCES job_posts(id) ON DELETE SET NULL,
    candidate_name TEXT NOT NULL DEFAULT '',
    candidate_email TEXT NOT NULL,
    position_title TEXT NOT NULL DEFAULT '',
    department TEXT NOT NULL DEFAULT '',
    location TEXT NOT NULL DEFAULT '',
    joining_date DATE,
    offer_valid_until DATE,
    ctc_annual TEXT NOT NULL DEFAULT '',
    monthly_ctc TEXT NOT NULL DEFAULT '',
    terms TEXT NOT NULL DEFAULT '',
    hr_name TEXT NOT NULL DEFAULT '',
    status TEXT NOT NULL DEFAULT 'draft' CHECK (status IN ('draft','sent','accepted','declined','expired')),
    sent_at TIMESTAMPTZ,
    responded_at TIMESTAMPTZ,
    candidate_phone TEXT NOT NULL DEFAULT '',
    id_type TEXT NOT NULL DEFAULT '',
    id_number TEXT NOT NULL DEFAULT '',
    notice_period TEXT NOT NULL DEFAULT '',
    signature_name TEXT NOT NULL DEFAULT '',
    accepted_terms BOOLEAN,
    start_date_confirmed BOOLEAN,
    notes TEXT NOT NULL DEFAULT '',
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    updated_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,
    deleted_at TIMESTAMPTZ
);

CREATE INDEX IF NOT EXISTS idx_recruitment_offers_application ON recruitment_offers(application_id);
CREATE INDEX IF NOT EXISTS idx_recruitment_offers_email ON recruitment_offers(lower(candidate_email));
CREATE INDEX IF NOT EXISTS idx_recruitment_offers_tenant ON recruitment_offers(tenant_id);
CREATE INDEX IF NOT EXISTS idx_recruitment_offers_deleted ON recruitment_offers(deleted_at);
