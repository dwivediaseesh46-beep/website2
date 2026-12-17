using Npgsql;
using Savior.BuildingBlocks.Auditing;
using Savior.BuildingBlocks.Security;
using Savior.Infrastructure.Persistence;
using Savior.Modules.Identity.Domain;

namespace Savior.Modules.Identity.Data;

public interface ISessionStore
{
    Task RegisterJtiAsync(string jti, string userId, string expiresAtText, CancellationToken cancellationToken = default);
    Task<AppUser?> GetUserByActiveJtiAsync(string jti, CancellationToken cancellationToken = default);
    Task DeleteByJtiAsync(string jti, CancellationToken cancellationToken = default);
    Task DeleteAllForUserAsync(string userId, CancellationToken cancellationToken = default);
}

public sealed class SessionRepository : ISessionStore
{
    private readonly IDatabaseConnectionFactory _factory;
    private readonly IAuditWriter _audit;

    public SessionRepository(IDatabaseConnectionFactory factory, IAuditWriter audit)
    {
        _factory = factory;
        _audit = audit;
    }

    public async Task RegisterJtiAsync(string jti, string userId, string expiresAtText, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var cleanup = connection.CreateCommand();
        cleanup.CommandText = "DELETE FROM sessions WHERE expires_at <= @p1";
        cleanup.Parameters.Add(new NpgsqlParameter("p1", DateTimeOffset.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ")));
        await cleanup.ExecuteNonQueryAsync(cancellationToken);

        await using var insert = connection.CreateCommand();
        insert.CommandText = """
            INSERT INTO sessions (token_hash, user_id, expires_at, created_at)
            VALUES (@p1, @p2, @p3, @p4)
            """;
        insert.Parameters.Add(new NpgsqlParameter("p1", ScryptKdf.HashSessionToken(jti)));
        insert.Parameters.Add(new NpgsqlParameter("p2", Guid.TryParse(userId, out var userGuid) ? userGuid : userId));
        insert.Parameters.Add(new NpgsqlParameter("p3", expiresAtText));
        insert.Parameters.Add(new NpgsqlParameter("p4", DateTimeOffset.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ")));
        await insert.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<AppUser?> GetUserByActiveJtiAsync(string jti, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT u.id, u.username, u.email, u.full_name, u.department, u.role, u.profile_type,
                u.tenant_id, COALESCE(u.created_id, ''), COALESCE(u.updated_id, ''), u.created_date, u.updated_date, u.created_at
            FROM sessions s JOIN users u ON u.id = s.user_id
            WHERE s.token_hash = @p1 AND s.expires_at > @p2 AND u.deleted_at IS NULL
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", ScryptKdf.HashSessionToken(jti)));
        command.Parameters.Add(new NpgsqlParameter("p2", DateTimeOffset.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ")));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? UserRepository.ReadUser(reader) : null;
    }

    public async Task DeleteByJtiAsync(string jti, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(jti)) return;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM sessions WHERE token_hash = @p1";
        command.Parameters.Add(new NpgsqlParameter("p1", ScryptKdf.HashSessionToken(jti)));
        await command.ExecuteNonQueryAsync(cancellationToken);

        await _audit.WriteAsync(new AuditEntry
        {
            Action = AuditAction.Logout,
            Entity = "sessions",
            EntityId = jti,
            Metadata = new Dictionary<string, object?> { ["revoked"] = true }
        }, cancellationToken);
    }

    public async Task DeleteAllForUserAsync(string userId, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM sessions WHERE user_id = @p1";
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.TryParse(userId, out var userGuid) ? userGuid : userId));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}

public sealed class SessionUserResolver : Savior.BuildingBlocks.Authorization.ISessionUserResolver
{
    private readonly ISessionStore _sessions;

    public SessionUserResolver(ISessionStore sessions) => _sessions = sessions;

    public async Task<ActorInfo?> ResolveByJtiAsync(string jti, CancellationToken cancellationToken = default)
    {
        var user = await _sessions.GetUserByActiveJtiAsync(jti, cancellationToken);
        return user is null
            ? null
            : new ActorInfo(user.Id, user.Username, user.Role, user.ProfileType, user.TenantId, user.Email);
    }
}
