-- Savior.Modules.Leadership — leadership team table
CREATE TABLE IF NOT EXISTS leadership_team (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    name TEXT NOT NULL,
    title TEXT NOT NULL,
    category TEXT NOT NULL DEFAULT 'executive',
    message TEXT NOT NULL DEFAULT '',
    photo_url TEXT NOT NULL DEFAULT '',
    video_url TEXT NOT NULL DEFAULT '',
    sort_order INTEGER NOT NULL DEFAULT 0,
    is_active BOOLEAN NOT NULL DEFAULT true,
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL
);

CREATE INDEX IF NOT EXISTS idx_leadership_sort ON leadership_team(sort_order);
CREATE INDEX IF NOT EXISTS idx_leadership_category ON leadership_team(category);
