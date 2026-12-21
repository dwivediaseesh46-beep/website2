-- Savior.Modules.CustomFields — add display mask columns to custom_field_defs
ALTER TABLE custom_field_defs
    ADD COLUMN IF NOT EXISTS mask_enabled BOOLEAN NOT NULL DEFAULT false,
    ADD COLUMN IF NOT EXISTS mask_pattern TEXT NOT NULL DEFAULT 'xxxx';
