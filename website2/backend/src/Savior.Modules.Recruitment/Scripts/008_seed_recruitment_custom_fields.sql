-- Savior.Modules.Recruitment — starter custom fields for recruitment forms.
-- These are ordinary rows in custom_field_defs (Savior.Modules.CustomFields);
-- HR can edit/deactivate them from Settings > Custom Fields. ON CONFLICT keeps
-- re-runs idempotent and preserves admin edits.
INSERT INTO custom_field_defs (label, key, type, required, options, placeholder, sort_order, is_active, target, tenant_id, created_id, updated_id, created_date, updated_date, created_at, updated_at)
VALUES ('Hiring priority', 'hiring_priority', 'listbox', false, '["Critical","High","Medium","Low"]'::jsonb, 'Select priority', 10, true, 'recruitment/job-post', 'T20261215000001', 'system', 'system', now(), now(), to_char(now() AT TIME ZONE 'utc','YYYY-MM-DD"T"HH24:MI:SS"Z"'), to_char(now() AT TIME ZONE 'utc','YYYY-MM-DD"T"HH24:MI:SS"Z"'))
ON CONFLICT DO NOTHING;

INSERT INTO custom_field_defs (label, key, type, required, options, placeholder, sort_order, is_active, target, tenant_id, created_id, updated_id, created_date, updated_date, created_at, updated_at)
VALUES ('Hiring manager', 'hiring_manager', 'text', false, '[]'::jsonb, 'Hiring manager name', 20, true, 'recruitment/job-post', 'T20261215000001', 'system', 'system', now(), now(), to_char(now() AT TIME ZONE 'utc','YYYY-MM-DD"T"HH24:MI:SS"Z"'), to_char(now() AT TIME ZONE 'utc','YYYY-MM-DD"T"HH24:MI:SS"Z"'))
ON CONFLICT DO NOTHING;

INSERT INTO custom_field_defs (label, key, type, required, options, placeholder, sort_order, is_active, target, tenant_id, created_id, updated_id, created_date, updated_date, created_at, updated_at)
VALUES ('Budget approved', 'budget_approved', 'radio', false, '["Yes","No"]'::jsonb, '', 30, true, 'recruitment/job-post', 'T20261215000001', 'system', 'system', now(), now(), to_char(now() AT TIME ZONE 'utc','YYYY-MM-DD"T"HH24:MI:SS"Z"'), to_char(now() AT TIME ZONE 'utc','YYYY-MM-DD"T"HH24:MI:SS"Z"'))
ON CONFLICT DO NOTHING;

INSERT INTO custom_field_defs (label, key, type, required, options, placeholder, sort_order, is_active, target, tenant_id, created_id, updated_id, created_date, updated_date, created_at, updated_at)
VALUES ('Candidate photo', 'photo', 'photo', false, '[]'::jsonb, 'Upload photo', 10, true, 'recruitment/candidate-apply', 'T20261215000001', 'system', 'system', now(), now(), to_char(now() AT TIME ZONE 'utc','YYYY-MM-DD"T"HH24:MI:SS"Z"'), to_char(now() AT TIME ZONE 'utc','YYYY-MM-DD"T"HH24:MI:SS"Z"'))
ON CONFLICT DO NOTHING;

INSERT INTO custom_field_defs (label, key, type, required, options, placeholder, sort_order, is_active, target, tenant_id, created_id, updated_id, created_date, updated_date, created_at, updated_at)
VALUES ('Candidate signature', 'signature', 'signature', false, '[]'::jsonb, 'Signature', 20, true, 'recruitment/candidate-apply', 'T20261215000001', 'system', 'system', now(), now(), to_char(now() AT TIME ZONE 'utc','YYYY-MM-DD"T"HH24:MI:SS"Z"'), to_char(now() AT TIME ZONE 'utc','YYYY-MM-DD"T"HH24:MI:SS"Z"'))
ON CONFLICT DO NOTHING;

INSERT INTO custom_field_defs (label, key, type, required, options, placeholder, sort_order, is_active, target, tenant_id, created_id, updated_id, created_date, updated_date, created_at, updated_at)
VALUES ('Willing to relocate', 'willing_to_relocate', 'radio', false, '["Yes","No"]'::jsonb, '', 30, true, 'recruitment/candidate-apply', 'T20261215000001', 'system', 'system', now(), now(), to_char(now() AT TIME ZONE 'utc','YYYY-MM-DD"T"HH24:MI:SS"Z"'), to_char(now() AT TIME ZONE 'utc','YYYY-MM-DD"T"HH24:MI:SS"Z"'))
ON CONFLICT DO NOTHING;

INSERT INTO custom_field_defs (label, key, type, required, options, placeholder, sort_order, is_active, target, tenant_id, created_id, updated_id, created_date, updated_date, created_at, updated_at)
VALUES ('Years of experience', 'years_experience', 'number', false, '[]'::jsonb, 'e.g. 4', 40, true, 'recruitment/candidate-apply', 'T20261215000001', 'system', 'system', now(), now(), to_char(now() AT TIME ZONE 'utc','YYYY-MM-DD"T"HH24:MI:SS"Z"'), to_char(now() AT TIME ZONE 'utc','YYYY-MM-DD"T"HH24:MI:SS"Z"'))
ON CONFLICT DO NOTHING;
