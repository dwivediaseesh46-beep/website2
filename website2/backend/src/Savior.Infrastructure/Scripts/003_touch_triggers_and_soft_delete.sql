-- Savior.Infrastructure — generic touch trigger + soft-delete procedure
-- applied to every table. Idempotent.

-- Generic function: bump updated_date on any UPDATE.
CREATE OR REPLACE FUNCTION savior_touch_updated_at() RETURNS trigger
LANGUAGE plpgsql AS $$
BEGIN
    NEW.updated_date := now();
    RETURN NEW;
END;
$$;

-- Apply touch trigger to every table that has an updated_date column.
DO $$
DECLARE r record;
BEGIN
    FOR r IN
        SELECT table_schema || '.' || table_name AS tbl
        FROM information_schema.columns
        WHERE column_name = 'updated_date'
          AND table_schema NOT IN ('pg_catalog','information_schema')
    LOOP
        EXECUTE format('DROP TRIGGER IF EXISTS trg_%I_touch ON %I',
            split_part(r.tbl, '.', 2), r.tbl);
        EXECUTE format('CREATE TRIGGER trg_%I_touch BEFORE UPDATE ON %I
            FOR EACH ROW EXECUTE FUNCTION savior_touch_updated_at()',
            split_part(r.tbl, '.', 2), r.tbl);
    END LOOP;
END $$;

-- Generic soft-delete stored procedure using CTE/UPDATE.
-- Marks a row deleted by primary key (id) + tenant, setting deleted_at = now().
-- Returns the number of rows soft-deleted.
CREATE OR REPLACE PROCEDURE savior_soft_delete(
    p_table text,
    p_id uuid,
    p_tenant_id text,
    OUT p_deleted int
)
LANGUAGE plpgsql AS $$
BEGIN
    EXECUTE format(
        'WITH del AS (
            UPDATE %I
            SET deleted_at = now(), updated_date = now()
            WHERE id = $1
              AND tenant_id = $2
              AND deleted_at IS NULL
            RETURNING 1
        )
        SELECT COUNT(*) FROM del',
        p_table
    ) USING p_id, p_tenant_id INTO p_deleted;
END;
$$;
