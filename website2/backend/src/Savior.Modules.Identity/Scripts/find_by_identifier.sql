SELECT id, username, email, full_name, department, role, profile_type,
    tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at,
    password_hash
FROM users
WHERE (lower(email) = @p1 OR lower(username) = @p1) AND deleted_at IS NULL
