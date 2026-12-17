using Npgsql;
using Savior.BuildingBlocks.Common;
using Savior.BuildingBlocks.Tenancy;
using Savior.Infrastructure.Persistence;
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

public sealed class RoleRepository : IRoleStore, IRoleCatalog
{
    private const string RoleSelect = """
        SELECT r.id, r.code, r.label, r.description, r.is_system, r.is_active,
            r.tenant_id, COALESCE(r.created_id, ''), COALESCE(r.updated_id, ''), r.created_date, r.updated_date, r.created_at, r.updated_at,
            (SELECT COUNT(*) FROM users u WHERE lower(u.role) = lower(r.code) AND u.tenant_id = r.tenant_id AND u.deleted_at IS NULL) AS user_count
        FROM roles r
        """;

    private readonly IDatabaseConnectionFactory _factory;

    public RoleRepository(IDatabaseConnectionFactory factory) => _factory = factory;

    public async Task<bool> IsUsableAsync(string code, string tenantId, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT EXISTS(SELECT 1 FROM roles
                          WHERE lower(code) = lower(@p1) AND tenant_id = @p2 AND is_active AND deleted_at IS NULL)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", code.Trim()));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        var result = await command.ExecuteScalarAsync(cancellationToken);
        return result is true;
    }

    public async Task<List<DbRole>> ListAsync(string tenantId, CancellationToken cancellationToken = default)
    {
        var roles = new List<DbRole>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = RoleSelect + " WHERE r.deleted_at IS NULL AND r.tenant_id = @p1 ORDER BY r.is_system DESC, r.code ASC";
        command.Parameters.Add(new NpgsqlParameter("p1", tenantId));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            roles.Add(ReadRole(reader));
        return roles;
    }

    public async Task<DbRole?> GetByIdAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = RoleSelect + " WHERE r.id = @p1 AND r.tenant_id = @p2 AND r.deleted_at IS NULL";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadRole(reader) : null;
    }

    public async Task<(string Id, bool IsDeleted)?> FindByCodeAsync(string code, string tenantId, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT id, deleted_at IS NOT NULL FROM roles WHERE lower(code) = @p1 AND tenant_id = @p2";
        command.Parameters.Add(new NpgsqlParameter("p1", code));
        command.Parameters.Add(new NpgsqlParameter("p2", tenantId));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return null;
        return (reader.GetGuid(0).ToString(), reader.GetBoolean(1));
    }

    public async Task CreateAsync(string id, string code, string label, string description, string tenantId, string actorId,
        DateTimeOffset now, string nowText, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO roles (id, code, label, description, is_system, is_active,
                tenant_id, created_id, updated_id, created_date, updated_date, created_at, updated_at)
            VALUES (@p1, @p2, @p3, @p4, false, true, @p5, @p6, @p6, @p7, @p7, @p8, @p8)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(id)));
        command.Parameters.Add(new NpgsqlParameter("p2", code));
        command.Parameters.Add(new NpgsqlParameter("p3", label));
        command.Parameters.Add(new NpgsqlParameter("p4", description));
        command.Parameters.Add(new NpgsqlParameter("p5", tenantId));
        command.Parameters.Add(new NpgsqlParameter("p6", actorId));
        command.Parameters.Add(new NpgsqlParameter("p7", now));
        command.Parameters.Add(new NpgsqlParameter("p8", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task RestoreAsync(string id, string label, string description, string actorId, DateTimeOffset now, string nowText,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE roles SET label = @p2, description = @p3, is_active = true, deleted_at = NULL,
                updated_id = @p4, updated_date = @p5, updated_at = @p6
            WHERE id = @p1
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(id)));
        command.Parameters.Add(new NpgsqlParameter("p2", label));
        command.Parameters.Add(new NpgsqlParameter("p3", description));
        command.Parameters.Add(new NpgsqlParameter("p4", actorId));
        command.Parameters.Add(new NpgsqlParameter("p5", now));
        command.Parameters.Add(new NpgsqlParameter("p6", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task UpdateAsync(string id, string label, string description, bool isActive, string actorId, DateTimeOffset now, string nowText,
        string tenantId, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE roles SET label = @p2, description = @p3, is_active = @p4,
                updated_id = @p5, updated_date = @p6, updated_at = @p7
            WHERE id = @p1 AND tenant_id = @p8 AND deleted_at IS NULL
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(id)));
        command.Parameters.Add(new NpgsqlParameter("p2", label));
        command.Parameters.Add(new NpgsqlParameter("p3", description));
        command.Parameters.Add(new NpgsqlParameter("p4", isActive));
        command.Parameters.Add(new NpgsqlParameter("p5", actorId));
        command.Parameters.Add(new NpgsqlParameter("p6", now));
        command.Parameters.Add(new NpgsqlParameter("p7", nowText));
        command.Parameters.Add(new NpgsqlParameter("p8", tenantId));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task SoftDeleteAsync(string id, string actorId, DateTimeOffset now, string nowText, string tenantId,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE roles SET deleted_at = now(), updated_id = @p2, updated_date = @p3, updated_at = @p4
            WHERE id = @p1 AND tenant_id = @p5 AND deleted_at IS NULL
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(id)));
        command.Parameters.Add(new NpgsqlParameter("p2", actorId));
        command.Parameters.Add(new NpgsqlParameter("p3", now));
        command.Parameters.Add(new NpgsqlParameter("p4", nowText));
        command.Parameters.Add(new NpgsqlParameter("p5", tenantId));
        await command.ExecuteNonQueryAsync(cancellationToken);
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
