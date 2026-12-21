-- Savior.Identity module — enterprise columns migration for existing users table
-- (ported from legacy Go migrateUsersRoleCheck)
ALTER TABLE users ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMPTZ;
ALTER TABLE users ADD COLUMN IF NOT EXISTS tenant_id TEXT NOT NULL DEFAULT 'T20261215000001';
ALTER TABLE users ADD COLUMN IF NOT EXISTS created_id TEXT;
ALTER TABLE users ADD COLUMN IF NOT EXISTS updated_id TEXT;
ALTER TABLE users ADD COLUMN IF NOT EXISTS created_date TIMESTAMPTZ NOT NULL DEFAULT now();
ALTER TABLE users ADD COLUMN IF NOT EXISTS updated_date TIMESTAMPTZ NOT NULL DEFAULT now();

-- Backfill enterprise dates from legacy RFC3339 text timestamps.
UPDATE users
SET created_date = created_at::timestamptz, updated_date = created_at::timestamptz
WHERE created_at LIKE '20%'
  AND (created_date IS NULL OR updated_date IS NULL);

-- Drop the legacy users.role CHECK constraint; role validity is enforced in
-- code against the roles catalog (Savior.Modules.Roles.IRoleCatalog.IsUsableAsync)
-- so roles added via the Roles grid become assignable immediately.
DO $$
DECLARE
    constraint_name TEXT;
BEGIN
    SELECT conname INTO constraint_name
    FROM pg_constraint
    WHERE conrelid = 'users'::regclass AND contype = 'c'
      AND pg_get_constraintdef(oid) LIKE '%tenantadmin%'
    LIMIT 1;
    IF constraint_name IS NOT NULL THEN
        EXECUTE format('ALTER TABLE users DROP CONSTRAINT %I', constraint_name);
    END IF;
END $$;
