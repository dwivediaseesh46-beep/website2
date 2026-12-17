-- Savior.Modules.Roles — built-in system roles seed (idempotent, preserves edits)
INSERT INTO roles (code, label, description, is_system, is_active, tenant_id, created_date, updated_date, created_at, updated_at)
VALUES ('tenantadmin', 'Tenant Admin', 'Full tenant administration', true, true, 'T20261215000001',
        now(), now(),
        to_char(now() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"'),
        to_char(now() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"'))
ON CONFLICT DO NOTHING;

INSERT INTO roles (code, label, description, is_system, is_active, tenant_id, created_date, updated_date, created_at, updated_at)
VALUES ('admin', 'Admin', 'Administrator access', true, true, 'T20261215000001',
        now(), now(),
        to_char(now() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"'),
        to_char(now() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"'))
ON CONFLICT DO NOTHING;

INSERT INTO roles (code, label, description, is_system, is_active, tenant_id, created_date, updated_date, created_at, updated_at)
VALUES ('approver', 'Approver', 'Approvals: recruitment, visitor gate pass & CRM', true, true, 'T20261215000001',
        now(), now(),
        to_char(now() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"'),
        to_char(now() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"'))
ON CONFLICT DO NOTHING;

INSERT INTO roles (code, label, description, is_system, is_active, tenant_id, created_date, updated_date, created_at, updated_at)
VALUES ('customer', 'Customer', 'Customer portal access', true, true, 'T20261215000001',
        now(), now(),
        to_char(now() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"'),
        to_char(now() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"'))
ON CONFLICT DO NOTHING;

INSERT INTO roles (code, label, description, is_system, is_active, tenant_id, created_date, updated_date, created_at, updated_at)
VALUES ('vendor', 'Vendor', 'Supplier / vendor portal access', true, true, 'T20261215000001',
        now(), now(),
        to_char(now() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"'),
        to_char(now() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"'))
ON CONFLICT DO NOTHING;

INSERT INTO roles (code, label, description, is_system, is_active, tenant_id, created_date, updated_date, created_at, updated_at)
VALUES ('viewer', 'Viewer', 'Read-only viewer', true, true, 'T20261215000001',
        now(), now(),
        to_char(now() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"'),
        to_char(now() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"'))
ON CONFLICT DO NOTHING;

INSERT INTO roles (code, label, description, is_system, is_active, tenant_id, created_date, updated_date, created_at, updated_at)
VALUES ('visitor', 'Visitor', 'Visitor pass portal access', true, true, 'T20261215000001',
        now(), now(),
        to_char(now() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"'),
        to_char(now() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"'))
ON CONFLICT DO NOTHING;
