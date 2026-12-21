-- Savior.Modules.Engagement — Polls, poll options, poll votes
CREATE TABLE IF NOT EXISTS engagement_polls (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    code TEXT NOT NULL,
    title TEXT NOT NULL,
    description TEXT NOT NULL DEFAULT '',
    poll_type TEXT NOT NULL DEFAULT 'single',
    status TEXT NOT NULL DEFAULT 'draft',
    start_date TIMESTAMPTZ,
    end_date TIMESTAMPTZ,
    allow_anonymous BOOLEAN NOT NULL DEFAULT false,
    allow_vote_change BOOLEAN NOT NULL DEFAULT false,
    max_votes_per_user INTEGER NOT NULL DEFAULT 1,
    target_audience JSONB NOT NULL DEFAULT '[]'::jsonb,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    updated_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,
    deleted_at TIMESTAMPTZ
);

CREATE INDEX IF NOT EXISTS idx_engagement_polls_code ON engagement_polls(lower(code));
CREATE INDEX IF NOT EXISTS idx_engagement_polls_tenant ON engagement_polls(tenant_id);
CREATE INDEX IF NOT EXISTS idx_engagement_polls_status ON engagement_polls(status);
CREATE INDEX IF NOT EXISTS idx_engagement_polls_dates ON engagement_polls(start_date, end_date);
CREATE INDEX IF NOT EXISTS idx_engagement_polls_deleted ON engagement_polls(deleted_at);

CREATE TABLE IF NOT EXISTS engagement_poll_options (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    poll_id UUID NOT NULL REFERENCES engagement_polls(id) ON DELETE CASCADE,
    title TEXT NOT NULL,
    description TEXT NOT NULL DEFAULT '',
    sort_order INTEGER NOT NULL DEFAULT 0,
    color TEXT NOT NULL DEFAULT '',
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS idx_engagement_poll_options_poll ON engagement_poll_options(poll_id);
CREATE INDEX IF NOT EXISTS idx_engagement_poll_options_tenant ON engagement_poll_options(tenant_id);

CREATE TABLE IF NOT EXISTS engagement_poll_votes (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    poll_id UUID NOT NULL REFERENCES engagement_polls(id) ON DELETE CASCADE,
    option_id UUID NOT NULL REFERENCES engagement_poll_options(id) ON DELETE CASCADE,
    voter_id TEXT,
    voter_ip TEXT NOT NULL DEFAULT '',
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_at TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS idx_engagement_poll_votes_poll ON engagement_poll_votes(poll_id);
CREATE INDEX IF NOT EXISTS idx_engagement_poll_votes_option ON engagement_poll_votes(option_id);
CREATE INDEX IF NOT EXISTS idx_engagement_poll_votes_voter ON engagement_poll_votes(voter_id);
CREATE INDEX IF NOT EXISTS idx_engagement_poll_votes_tenant ON engagement_poll_votes(tenant_id);
CREATE UNIQUE INDEX IF NOT EXISTS idx_engagement_poll_votes_poll_voter ON engagement_poll_votes(poll_id, voter_id) WHERE voter_id IS NOT NULL;
