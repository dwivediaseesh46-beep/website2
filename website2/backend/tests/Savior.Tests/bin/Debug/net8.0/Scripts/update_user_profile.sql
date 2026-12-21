UPDATE users SET full_name = @p1, department = @p2, role = @p3, profile_type = @p4,
    updated_id = @p5, updated_date = @p6
WHERE id = @p7 AND deleted_at IS NULL
