SELECT COUNT(*) FROM users WHERE role IN (@p1, @p2) AND deleted_at IS NULL
