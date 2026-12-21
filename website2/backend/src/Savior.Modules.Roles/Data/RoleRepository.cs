using Npgsql;
using Savior.BuildingBlocks.Common;
using Savior.BuildingBlocks.Tenancy;
using Savior.Infrastructure.Persistence;
using Savior.Modules.Common.Data;
using Savior.Modules.Roles.Domain;

namespace Savior.Modules.Roles.Data;

public interface IRoleCatalog
{
    Task<bool> IsUsableAsync(string code, string tenantId, CancellationToken cancellationToken = default);
}

public interface IRoleStore
{
    Task<List<DbRole>> ListAsync(string tenantId, CancellationToken cancellationToken = default);
    Task<DbRole?> GetByIdAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<(string Id, bool IsDeleted)?> FindByCodeAsync(string code, string tenantId, CancellationToken cancellationToken = default);
    Task CreateAsync(string id, string code, string label, string description, string tenantId, string actorId,
        DateTimeOffset now, string nowText, CancellationToken cancellationToken = default);
    Task RestoreAsync(string id, string label, string description, string actorId, DateTimeOffset now, string nowText,
        CancellationToken cancellationToken = default);
    Task UpdateAsync(string id, string label, string description, bool isActive, string actorId, DateTimeOffset now, string nowText,
        string tenantId, CancellationToken cancellationToken = default);
    Task SoftDeleteAsync(string id, string actorId, DateTimeOffset now, string nowText, string tenantId,
        CancellationToken cancellationToken = default);
}

public sealed class RoleRepository : GenericRepository, IRoleStore, IRoleCatalog
{
    private const string RoleSelect = """
        SELECT r.id, r.code, r.label, r.description, r.is_system, r.is_active,
            r.tenant_id, COALESCE(r.created_id, ''), COALESCE(r.updated_id, ''), r.created_date, r.updated_date, r.created_at, r.updated_at,
            (SELECT COUNT(*) FROM users u WHERE lower(u.role) = lower(r.code) AND u.tenant_id = r.tenant_id AND u.deleted_at IS NULL) AS user_count
        FROM roles r
        """;

    public RoleRepository(IDatabaseConnectionFactory factory) : base(factory) { }

    public async Task<bool> IsUsableAsync(string code, string tenantId, CancellationToken cancellationToken = default)
    {
        var sql = """
            SELECT EXISTS(SELECT 1 FROM roles
                          WHERE lower(code) = lower(@p1) AND tenant_id = @p2 AND is_active AND deleted_at IS NULL)
            """;
        await using var reader = await ExecuteReaderAsync(sql, new NpgsqlParameter("p1", code.Trim()), new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        return await reader.ReadAsync(cancellationToken) ? reader.GetBoolean(0) : false;
    }

    public async Task<List<DbRole>> ListAsync(string tenantId, CancellationToken cancellationToken = default)
    {
        var roles = new List<DbRole>();
        var sql = RoleSelect + " WHERE r.deleted_at IS NULL AND r.tenant_id = @p1 ORDER BY r.is_system DESC, r.code ASC";
        await using var reader = await ExecuteReaderAsync(sql, new NpgsqlParameter("p1", tenantId));
        while (await reader.ReadAsync(cancellationToken))
            roles.Add(ReadRole(reader));
        return roles;
    }

    public async Task<DbRole?> GetByIdAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        var sql = RoleSelect + " WHERE r.id = @p1 AND r.tenant_id = @p2 AND r.deleted_at IS NULL";
        await using var reader = await ExecuteReaderAsync(sql, new NpgsqlParameter("p1", guid), new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        return await reader.ReadAsync(cancellationToken) ? ReadRole(reader) : null;
    }

    public async Task<(string Id, bool IsDeleted)?> FindByCodeAsync(string code, string tenantId, CancellationToken cancellationToken = default)
    {
        var sql = "SELECT id, deleted_at IS NOT NULL FROM roles WHERE lower(code) = @p1 AND tenant_id = @p2";
        await using var reader = await ExecuteReaderAsync(sql, new NpgsqlParameter("p1", code), new NpgsqlParameter("p2", tenantId));
        if (!await reader.ReadAsync(cancellationToken)) return null;
        return (reader.GetGuid(0).ToString(), reader.GetBoolean(1));
    }

    public async Task CreateAsync(string id, string code, string label, string description, string tenantId, string actorId,
        DateTimeOffset now, string nowText, CancellationToken cancellationToken = default)
    {
        var sql = """
            INSERT INTO roles (id, code, label, description, is_system, is_active,
                tenant_id, created_id, updated_id, created_date, updated_date, created_at, updated_at)
            VALUES (@p1, @p2, @p3, @p4, false, true, @p5, @p6, @p6, @p7, @p7, @p8, @p8)
            """;
        await ExecuteNonQueryAsync(sql, new NpgsqlParameter("p1", Guid.Parse(id)),
            new NpgsqlParameter("p2", code), new NpgsqlParameter("p3", label), new NpgsqlParameter("p4", description),
            new NpgsqlParameter("p5", tenantId), new NpgsqlParameter("p6", actorId),
            new NpgsqlParameter("p7", now), new NpgsqlParameter("p8", nowText));
    }

    public async Task RestoreAsync(string id, string label, string description, string actorId, DateTimeOffset now, string nowText,
        CancellationToken cancellationToken = default)
    {
        var sql = """
            UPDATE roles SET label = @p2, description = @p3, is_active = true, deleted_at = NULL,
                updated_id = @p4, updated_date = @p5, updated_at = @p6
            WHERE id = @p1
            """;
        await ExecuteNonQueryAsync(sql, new NpgsqlParameter("p1", Guid.Parse(id)),
            new NpgsqlParameter("p2", label), new NpgsqlParameter("p3", description),
            new NpgsqlParameter("p4", actorId), new NpgsqlParameter("p5", now), new NpgsqlParameter("p6", nowText));
    }

    public async Task UpdateAsync(string id, string label, string description, bool isActive, string actorId, DateTimeOffset now, string nowText,
        string tenantId, CancellationToken cancellationToken = default)
    {
        var sql = """
            UPDATE roles SET label = @p2, description = @p3, is_active = @p4,
                updated_id = @p5, updated_date = @p6, updated_at = @p7
            WHERE id = @p1 AND tenant_id = @p8 AND deleted_at IS NULL
            """;
        await ExecuteNonQueryAsync(sql, new NpgsqlParameter("p1", Guid.Parse(id)),
            new NpgsqlParameter("p2", label), new NpgsqlParameter("p3", description),
            new NpgsqlParameter("p4", isActive), new NpgsqlParameter("p5", actorId),
            new NpgsqlParameter("p6", now), new NpgsqlParameter("p7", nowText),
            new NpgsqlParameter("p8", tenantId));
    }

    public async Task SoftDeleteAsync(string id, string actorId, DateTimeOffset now, string nowText, string tenantId,
        CancellationToken cancellationToken = default)
    {
        var sql = """
            UPDATE roles SET deleted_at = now(), updated_id = @p2, updated_date = @p3, updated_at = @p4
            WHERE id = @p1 AND tenant_id = @p5 AND deleted_at IS NULL
            """;
        await ExecuteNonQueryAsync(sql, new NpgsqlParameter("p1", Guid.Parse(id)),
            new NpgsqlParameter("p2", actorId), new NpgsqlParameter("p3", now), new NpgsqlParameter("p4", nowText),
            new NpgsqlParameter("p5", tenantId));
    }

    private static DbRole ReadRole(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0).ToString(),
        Code = reader.GetString(1),
        Label = reader.GetString(2),
        Description = reader.GetString(3),
        IsSystem = reader.GetBoolean(4),
        IsActive = reader.GetBoolean(5),
        TenantId = reader.GetString(6),
        CreatedId = reader.GetString(7),
        UpdatedId = reader.GetString(8),
        CreatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(9)),
        UpdatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(10)),
        CreatedAt = reader.GetString(11),
        UpdatedAt = reader.GetString(12),
        UserCount = Convert.ToInt32(reader.GetValue(13))
    };
}