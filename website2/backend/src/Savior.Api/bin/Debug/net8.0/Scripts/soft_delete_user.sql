UPDATE users SET deleted_at = now(), updated_id = @p2, updated_date = @p3
WHERE id = @p1 AND deleted_at IS NULL
