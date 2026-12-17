-- Savior.Modules.Users — grid-support indexes on the users table.
-- Table ownership: Savior.Modules.Identity (Scripts/001_extensions_and_users.sql).
-- This module owns the settings/users grid queries; keep its indexes here.
CREATE INDEX IF NOT EXISTS idx_users_deleted_at ON users(deleted_at);
CREATE INDEX IF NOT EXISTS idx_users_tenant ON users(tenant_id);
