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
        command.CommandText = SqlScriptLoader.Load("find_by_identifier");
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
        command.CommandText = SqlScriptLoader.Load("find_by_id");
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(id)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadUser(reader) : null;
    }

    public async Task<List<AppUser>> ListByTenantAsync(string tenantId, CancellationToken cancellationToken = default)
    {
        var users = new List<AppUser>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = SqlScriptLoader.Load("list_by_tenant");
        command.Parameters.Add(new NpgsqlParameter("p1", tenantId));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            users.Add(ReadUser(reader));
        }
        return users;
    }

    public async Task<int> CountAdminsAsync(CancellationToken cancellationToken = default) =>
        await ExecuteScalarAsync(SqlScriptLoader.Load("count_admins"), cancellationToken,
            new NpgsqlParameter("p1", AppRole.TenantAdmin), new NpgsqlParameter("p2", AppRole.Admin));

    public async Task<int> CountUsersAsync(CancellationToken cancellationToken = default) =>
        await ExecuteScalarAsync(SqlScriptLoader.Load("count_users"), cancellationToken);

    public async Task<int> CountTenantAdminsAsync(CancellationToken cancellationToken = default) =>
        await ExecuteScalarAsync(SqlScriptLoader.Load("count_tenant_admins"), cancellationToken,
            new NpgsqlParameter("p1", AppRole.TenantAdmin));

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

        await ExecuteNonQueryAsync(
            SqlScriptLoader.Load("insert_user"), cancellationToken,
            new NpgsqlParameter("p1", Guid.Parse(id)),
            new NpgsqlParameter("p2", username),
            new NpgsqlParameter("p3", email),
            new NpgsqlParameter("p4", fullName),
            new NpgsqlParameter("p5", department),
            new NpgsqlParameter("p6", role),
            new NpgsqlParameter("p7", profile),
            new NpgsqlParameter("p8", passwordHash),
            new NpgsqlParameter("p9", tenantId),
            new NpgsqlParameter("p10", createdById),
            new NpgsqlParameter("p11", now),
            new NpgsqlParameter("p12", now),
            new NpgsqlParameter("p13", now),
            new NpgsqlParameter("p14", createdAt)
        );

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

        await ExecuteNonQueryAsync(SqlScriptLoader.Load("update_user_profile"), cancellationToken,
            new NpgsqlParameter("p1", nextFullName),
            new NpgsqlParameter("p2", nextDepartment),
            new NpgsqlParameter("p3", nextRole),
            new NpgsqlParameter("p4", nextProfile),
            new NpgsqlParameter("p5", updatedById),
            new NpgsqlParameter("p6", DateTimeOffset.Parse(nowText)),
            new NpgsqlParameter("p7", Guid.Parse(id)));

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
        await ExecuteNonQueryAsync(
            SqlScriptLoader.Load("reset_user_password"), cancellationToken,
            new NpgsqlParameter("p1", ScryptKdf.HashPassword(password)),
            new NpgsqlParameter("p2", nextRole),
            new NpgsqlParameter("p3", nextProfile),
            new NpgsqlParameter("p4", Guid.Parse(userId)));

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
            await ExecuteNonQueryAsync(
                SqlScriptLoader.Load("set_env_admin"), cancellationToken,
                new NpgsqlParameter("p1", AppRole.TenantAdmin),
                new NpgsqlParameter("p2", UserProfileType.Staff),
                new NpgsqlParameter("p3", ScryptKdf.HashPassword(password)),
                new NpgsqlParameter("p4", Guid.Parse(existing.Id)));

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
        await ExecuteNonQueryAsync(
            SqlScriptLoader.Load("soft_delete_user"), cancellationToken,
            new NpgsqlParameter("p1", Guid.Parse(id)),
            new NpgsqlParameter("p2", actorId),
            new NpgsqlParameter("p3", DateTimeOffset.UtcNow));
    }

    private async Task ExecuteNonQueryAsync(string sql, CancellationToken cancellationToken = default, params NpgsqlParameter[] parameters)
    {
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddRange(parameters);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task<int> ExecuteScalarAsync(string sql, CancellationToken cancellationToken = default, params NpgsqlParameter[] parameters)
    {
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddRange(parameters);
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));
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
