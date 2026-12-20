SELECT COUNT(*) FROM users WHERE role = @p1 AND deleted_at IS NULL
