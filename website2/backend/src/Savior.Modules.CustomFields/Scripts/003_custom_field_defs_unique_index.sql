-- Savior.Modules.CustomFields — one live definition per (tenant, target, key).
-- (Moved here from Savior.Modules.Recruitment/000: an index belongs beside the
-- table it constrains, in the owning module's Scripts folder.)
CREATE UNIQUE INDEX IF NOT EXISTS ux_custom_field_defs_tenant_target_key
    ON custom_field_defs(tenant_id, target, lower(key)) WHERE deleted_at IS NULL;
