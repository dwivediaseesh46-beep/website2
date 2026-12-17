using Npgsql;
using Savior.BuildingBlocks.Auditing;
using Savior.BuildingBlocks.Common;
using Savior.BuildingBlocks.Security;
using Savior.BuildingBlocks.Tenancy;
using Savior.Infrastructure.Persistence;
using Savior.Modules.Identity.Domain;

namespace Savior.Modules.Identity.Data;

public interface IUserStore
{
    Task<UserWithHash?> FindByIdentifierAsync(string identifier, CancellationToken cancellationToken = default);
    Task<AppUser?> FindByIdAsync(string id, CancellationToken cancellationToken = default);
    Task<List<AppUser>> ListByTenantAsync(string tenantId, CancellationToken cancellationToken = default);
    Task<int> CountAdminsAsync(CancellationToken cancellationToken = default);
    Task<int> CountUsersAsync(CancellationToken cancellationToken = default);
    Task<int> CountTenantAdminsAsync(CancellationToken cancellationToken = default);
    Task<AppUser> CreateUserAsync(string email, string fullName, string department, string username, string password,
        string role, string profileType, string tenantId, string createdById, CancellationToken cancellationToken = default);
    Task<AppUser?> UpdateUserRoleAndProfileAsync(string id, string fullName, string department, string role, string profileType,
        string updatedById, CancellationToken cancellationToken = default);
    Task<AppUser?> ResetUserPasswordAndProfileAsync(string userId, string password, string? role, string? profileType,
        CancellationToken cancellationToken = default);
    Task<AppUser> UpsertEnvAdminUserAsync(string email, string password, CancellationToken cancellationToken = default);
    Task SoftDeleteUserAsync(string id, string actorId, CancellationToken cancellationToken = default);
}

public sealed class UserRepository : IUserStore
{
    private const string UserColumns = """
        id, username, email, full_name, department, role, profile_type,
        tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at
        """;

    private readonly IDatabaseConnectionFactory _factory;
    private readonly IAuditWriter _audit;

    public UserRepository(IDatabaseConnectionFactory factory, IAuditWriter audit)
    {
        _factory = factory;
        _audit = audit;
    }

    public async Task<UserWithHash?> FindByIdentifierAsync(string identifier, CancellationToken cancellationToken = default)
    {
        var normalized = identifier.Trim().ToLowerInvariant();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = $"""
            SELECT {UserColumns}, password_hash FROM users
            WHERE (lower(email) = @p1 OR lower(username) = @p1) AND deleted_at IS NULL
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", normalized));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return null;
        var user = ReadUser(reader);
        return new UserWithHash
        {
            Id = user.Id, Username = user.Username, Email = user.Email, FullName = user.FullName,
            Department = user.Department, Role = user.Role, ProfileType = user.ProfileType, TenantId = user.TenantId,
            CreatedId = user.CreatedId, UpdatedId = user.UpdatedId, CreatedDate = user.CreatedDate,
            UpdatedDate = user.UpdatedDate, CreatedAt = user.CreatedAt,
            PasswordHash = reader.GetString(13)
        };
    }

    public async Task<AppUser?> FindByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {UserColumns} FROM users WHERE id = @p1 AND deleted_at IS NULL";
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(id)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadUser(reader) : null;
    }

    public async Task<List<AppUser>> ListByTenantAsync(string tenantId, CancellationToken cancellationToken = default)
    {
        var users = new List<AppUser>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = $"""
            SELECT {UserColumns} FROM users
            WHERE deleted_at IS NULL AND tenant_id = @p1 ORDER BY created_at DESC
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", tenantId));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            users.Add(ReadUser(reader));
        return users;
    }

    public Task<int> CountAdminsAsync(CancellationToken ct = default) =>
        CountAsync("SELECT COUNT(*) FROM users WHERE role IN (@p1, @p2) AND deleted_at IS NULL",
            new NpgsqlParameter("1", AppRole.TenantAdmin), new NpgsqlParameter("2", AppRole.Admin), ct);

    public Task<int> CountUsersAsync(CancellationToken ct = default) =>
        CountAsync("SELECT COUNT(*) FROM users WHERE deleted_at IS NULL", null, null, ct);

    public Task<int> CountTenantAdminsAsync(CancellationToken ct = default) =>
        CountAsync("SELECT COUNT(*) FROM users WHERE role = @p1 AND deleted_at IS NULL",
            new NpgsqlParameter("1", AppRole.TenantAdmin), null, ct);

    private async Task<int> CountAsync(string sql, NpgsqlParameter? p1, NpgsqlParameter? p2, CancellationToken ct)
    {
        await using var connection = await _factory.OpenConnectionAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        if (p1 is not null) command.Parameters.Add(p1);
        if (p2 is not null) command.Parameters.Add(p2);
        var result = await command.ExecuteScalarAsync(ct);
        return Convert.ToInt32(result);
    }

    public async Task<AppUser> CreateUserAsync(string email, string fullName, string department, string username, string password,
        string role, string profileType, string tenantId, string createdById, CancellationToken cancellationToken = default)
    {
        var id = Guid.NewGuid().ToString();
        if (string.IsNullOrEmpty(username)) username = email;
        var profile = profileType;
        if (string.IsNullOrEmpty(profile))
            profile = role == AppRole.Visitor ? UserProfileType.Visitor : UserProfileType.Staff;
        var passwordHash = ScryptKdf.HashPassword(password);
        var now = DateTimeOffset.UtcNow;
        var createdAt = TimeFmt.Rfc3339(now);
        tenantId = TenantContext.TenantOrDefault(tenantId);
        if (string.IsNullOrWhiteSpace(createdById)) createdById = id;

        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO users (id, username, email, full_name, department, role, profile_type, password_hash,
                tenant_id, created_id, updated_id, created_date, updated_date, created_at)
            VALUES (@p1, @p2, @p3, @p4, @p5, @p6, @p7, @p8, @p9, @p10, @p10, @p11, @p11, @p12)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(id)));
        command.Parameters.Add(new NpgsqlParameter("p2", username));
        command.Parameters.Add(new NpgsqlParameter("p3", email));
        command.Parameters.Add(new NpgsqlParameter("p4", fullName));
        command.Parameters.Add(new NpgsqlParameter("p5", department));
        command.Parameters.Add(new NpgsqlParameter("p6", role));
        command.Parameters.Add(new NpgsqlParameter("p7", profile));
        command.Parameters.Add(new NpgsqlParameter("p8", passwordHash));
        command.Parameters.Add(new NpgsqlParameter("p9", tenantId));
        command.Parameters.Add(new NpgsqlParameter("p10", createdById));
        command.Parameters.Add(new NpgsqlParameter("p11", now));
        command.Parameters.Add(new NpgsqlParameter("p12", createdAt));
        await command.ExecuteNonQueryAsync(cancellationToken);

        await _audit.WriteAsync(new AuditEntry
        {
            Action = AuditAction.Create,
            Entity = "users",
            EntityId = id,
            ActorId = id,
            ActorRole = role,
            Metadata = new Dictionary<string, object?> { ["email"] = email, ["fullName"] = fullName }
        }, cancellationToken);

        return new AppUser
        {
            Id = id, Username = username, Email = email, FullName = fullName, Department = department,
            Role = role, ProfileType = profile, TenantId = tenantId, CreatedId = createdById,
            UpdatedId = createdById, CreatedDate = createdAt, UpdatedDate = createdAt, CreatedAt = createdAt
        };
    }

    public async Task<AppUser?> UpdateUserRoleAndProfileAsync(string id, string fullName, string department, string role,
        string profileType, string updatedById, CancellationToken cancellationToken = default)
    {
        var existing = await FindByIdAsync(id, cancellationToken);
        if (existing is null) return null;
        var nextFullName = string.IsNullOrWhiteSpace(fullName) ? existing.FullName : fullName.Trim();
        var nextDepartment = string.IsNullOrWhiteSpace(department) ? existing.Department : department.Trim();
        var nextRole = string.IsNullOrEmpty(role) ? existing.Role : role;
        var nextProfile = string.IsNullOrEmpty(profileType) ? existing.ProfileType : profileType;
        var nowText = TimeFmt.NowRfc3339();

        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE users SET full_name = @p1, department = @p2, role = @p3, profile_type = @p4,
                updated_id = @p5, updated_date = @p6
            WHERE id = @p7 AND deleted_at IS NULL
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", nextFullName));
        command.Parameters.Add(new NpgsqlParameter("p2", nextDepartment));
        command.Parameters.Add(new NpgsqlParameter("p3", nextRole));
        command.Parameters.Add(new NpgsqlParameter("p4", nextProfile));
        command.Parameters.Add(new NpgsqlParameter("p5", updatedById));
        command.Parameters.Add(new NpgsqlParameter("p6", DateTimeOffset.Parse(nowText)));
        command.Parameters.Add(new NpgsqlParameter("p7", Guid.Parse(id)));
        await command.ExecuteNonQueryAsync(cancellationToken);

        await _audit.WriteAsync(new AuditEntry
        {
            Action = AuditAction.Update,
            Entity = "users",
            EntityId = id,
            ActorRole = nextRole,
            OldValue = new Dictionary<string, object?>
            {
                ["fullName"] = existing.FullName, ["department"] = existing.Department,
                ["role"] = existing.Role, ["profileType"] = existing.ProfileType
            },
            NewValue = new Dictionary<string, object?>
            {
                ["fullName"] = nextFullName, ["department"] = nextDepartment,
                ["role"] = nextRole, ["profileType"] = nextProfile
            },
            Metadata = new Dictionary<string, object?> { ["role"] = nextRole, ["profileType"] = nextProfile }
        }, cancellationToken);

        return await FindByIdAsync(id, cancellationToken);
    }

    public async Task<AppUser?> ResetUserPasswordAndProfileAsync(string userId, string password, string? role, string? profileType,
        CancellationToken cancellationToken = default)
    {
        var existing = await FindByIdAsync(userId, cancellationToken);
        if (existing is null) return null;
        var nextRole = role ?? existing.Role;
        var nextProfile = profileType ?? existing.ProfileType;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "UPDATE users SET password_hash = @p1, role = @p2, profile_type = @p3 WHERE id = @p4";
        command.Parameters.Add(new NpgsqlParameter("p1", ScryptKdf.HashPassword(password)));
        command.Parameters.Add(new NpgsqlParameter("p2", nextRole));
        command.Parameters.Add(new NpgsqlParameter("p3", nextProfile));
        command.Parameters.Add(new NpgsqlParameter("p4", Guid.Parse(userId)));
        await command.ExecuteNonQueryAsync(cancellationToken);

        await _audit.WriteAsync(new AuditEntry
        {
            Action = AuditAction.Update,
            Entity = "users",
            EntityId = userId,
            Metadata = new Dictionary<string, object?>
            {
                ["passwordChanged"] = true, ["role"] = nextRole, ["profileType"] = nextProfile
            }
        }, cancellationToken);
        return await FindByIdAsync(userId, cancellationToken);
    }

    public async Task<AppUser> UpsertEnvAdminUserAsync(string email, string password, CancellationToken cancellationToken = default)
    {
        var normalized = email.Trim().ToLowerInvariant();
        var existing = await FindByIdentifierAsync(normalized, cancellationToken);
        if (existing is not null)
        {
            await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
            await using var command = connection.CreateCommand();
            command.CommandText = "UPDATE users SET role = @p1, profile_type = @p2, password_hash = @p3 WHERE id = @p4";
            command.Parameters.Add(new NpgsqlParameter("p1", AppRole.TenantAdmin));
            command.Parameters.Add(new NpgsqlParameter("p2", UserProfileType.Staff));
            command.Parameters.Add(new NpgsqlParameter("p3", ScryptKdf.HashPassword(password)));
            command.Parameters.Add(new NpgsqlParameter("p4", Guid.Parse(existing.Id)));
            await command.ExecuteNonQueryAsync(cancellationToken);

            await _audit.WriteAsync(new AuditEntry
            {
                Action = AuditAction.Update,
                Entity = "users",
                EntityId = existing.Id,
                ActorRole = AppRole.TenantAdmin,
                Metadata = new Dictionary<string, object?> { ["envAdminUpsert"] = true }
            }, cancellationToken);

            var updated = existing.ToAppUser();
            updated.Role = AppRole.TenantAdmin;
            updated.ProfileType = UserProfileType.Staff;
            return updated;
        }
        return await CreateUserAsync(normalized, normalized, "STJ Tenant Admin", normalized, password,
            AppRole.TenantAdmin, UserProfileType.Staff, TenantContext.DefaultTenantId, "", cancellationToken);
    }

    public async Task SoftDeleteUserAsync(string id, string actorId, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE users SET deleted_at = now(), updated_id = @p2, updated_date = @p3
            WHERE id = @p1 AND deleted_at IS NULL
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(id)));
        command.Parameters.Add(new NpgsqlParameter("p2", actorId));
        command.Parameters.Add(new NpgsqlParameter("p3", DateTimeOffset.UtcNow));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public static AppUser ReadUser(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0).ToString(),
        Username = reader.GetString(1),
        Email = reader.GetString(2),
        FullName = reader.GetString(3),
        Department = reader.GetString(4),
        Role = reader.GetString(5),
        ProfileType = reader.GetString(6),
        TenantId = reader.GetString(7),
        CreatedId = reader.GetString(8),
        UpdatedId = reader.GetString(9),
        CreatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(10)),
        UpdatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(11)),
        CreatedAt = reader.GetString(12)
    };

    public static string GenerateUniqueUsername(string prefix, string fullName)
    {
        var slug = new string(fullName.ToLowerInvariant()
            .Where(c => c is >= 'a' and <= 'z' or >= '0' and <= '9').ToArray());
        if (slug.Length > 8) slug = slug[..8];
        if (slug.Length == 0) slug = "user";
        return $"{prefix}_{slug}_{ScryptKdf.RandomHex(2)}";
    }

    public static string GenerateTemporaryPassword() => $"Stj#{ScryptKdf.RandomHex(6)}9";
}
