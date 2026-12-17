using Npgsql;
using Savior.BuildingBlocks.Auditing;
using Savior.BuildingBlocks.Common;
using Savior.Infrastructure.Persistence;
using Savior.Modules.Leadership.Domain;

namespace Savior.Modules.Leadership.Data;

public interface ILeadershipStore
{
    Task<List<LeadershipMember>> ListAsync(CancellationToken cancellationToken = default);
    Task<LeadershipMember?> GetByIdAsync(string id, CancellationToken cancellationToken = default);
    Task<LeadershipMember> UpsertAsync(string id, string name, string title, string category, string message,
        string photoUrl, string videoUrl, int sortOrder, bool isActive, CancellationToken cancellationToken = default);
    Task DeleteAsync(string id, CancellationToken cancellationToken = default);
}

public sealed class LeadershipRepository : ILeadershipStore
{
    private const string Columns = """
        id, name, title, category, message, photo_url, video_url, sort_order, is_active, created_at, updated_at
        """;

    private readonly IDatabaseConnectionFactory _factory;
    private readonly IAuditWriter _audit;

    public LeadershipRepository(IDatabaseConnectionFactory factory, IAuditWriter audit)
    {
        _factory = factory;
        _audit = audit;
    }

    public async Task<List<LeadershipMember>> ListAsync(CancellationToken cancellationToken = default)
    {
        var members = new List<LeadershipMember>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {Columns} FROM leadership_team ORDER BY sort_order ASC, created_at ASC";
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            members.Add(ReadMember(reader));
        return members;
    }

    public async Task<LeadershipMember?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {Columns} FROM leadership_team WHERE id = @p1";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadMember(reader) : null;
    }

    public async Task<LeadershipMember> UpsertAsync(string id, string name, string title, string category, string message,
        string photoUrl, string videoUrl, int sortOrder, bool isActive, CancellationToken cancellationToken = default)
    {
        var now = TimeFmt.NowRfc3339();
        string memberId;
        await using (var connection = await _factory.OpenConnectionAsync(cancellationToken))
        {
            await using var command = connection.CreateCommand();
            if (string.IsNullOrEmpty(id))
            {
                memberId = Guid.NewGuid().ToString();
                command.CommandText = """
                    INSERT INTO leadership_team (id, name, title, category, message, photo_url, video_url, sort_order, is_active, created_at, updated_at)
                    VALUES (@p1, @p2, @p3, @p4, @p5, @p6, @p7, @p8, @p9, @p10, @p11)
                    """;
                command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(memberId)));
                command.Parameters.Add(new NpgsqlParameter("p2", name));
                command.Parameters.Add(new NpgsqlParameter("p3", title));
                command.Parameters.Add(new NpgsqlParameter("p4", category));
                command.Parameters.Add(new NpgsqlParameter("p5", message));
                command.Parameters.Add(new NpgsqlParameter("p6", photoUrl));
                command.Parameters.Add(new NpgsqlParameter("p7", videoUrl));
                command.Parameters.Add(new NpgsqlParameter("p8", sortOrder));
                command.Parameters.Add(new NpgsqlParameter("p9", isActive));
                command.Parameters.Add(new NpgsqlParameter("p10", now));
                command.Parameters.Add(new NpgsqlParameter("p11", now));
            }
            else
            {
                memberId = id;
                command.CommandText = """
                    UPDATE leadership_team SET name = @p1, title = @p2, category = @p3, message = @p4, photo_url = @p5, video_url = @p6, sort_order = @p7, is_active = @p8, updated_at = @p9 WHERE id = @p10
                    """;
                command.Parameters.Add(new NpgsqlParameter("p1", name));
                command.Parameters.Add(new NpgsqlParameter("p2", title));
                command.Parameters.Add(new NpgsqlParameter("p3", category));
                command.Parameters.Add(new NpgsqlParameter("p4", message));
                command.Parameters.Add(new NpgsqlParameter("p5", photoUrl));
                command.Parameters.Add(new NpgsqlParameter("p6", videoUrl));
                command.Parameters.Add(new NpgsqlParameter("p7", sortOrder));
                command.Parameters.Add(new NpgsqlParameter("p8", isActive));
                command.Parameters.Add(new NpgsqlParameter("p9", now));
                command.Parameters.Add(new NpgsqlParameter("p10", Guid.Parse(memberId)));
            }
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        var member = await GetByIdAsync(memberId, cancellationToken)
            ?? throw new InvalidOperationException($"leadership member not found after upsert: {memberId}");

        await _audit.WriteAsync(new AuditEntry
        {
            Action = AuditAction.Update,
            Entity = "leadership_team",
            EntityId = memberId,
            Metadata = new Dictionary<string, object?>
            {
                ["name"] = name, ["title"] = title, ["category"] = category
            }
        }, cancellationToken);
        return member;
    }

    public async Task DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM leadership_team WHERE id = @p1";
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(id)));
        await command.ExecuteNonQueryAsync(cancellationToken);

        await _audit.WriteAsync(new AuditEntry
        {
            Action = AuditAction.Delete,
            Entity = "leadership_team",
            EntityId = id,
            Metadata = new Dictionary<string, object?> { ["deleted"] = true }
        }, cancellationToken);
    }

    private static LeadershipMember ReadMember(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0).ToString(),
        Name = reader.GetString(1),
        Title = reader.GetString(2),
        Category = reader.GetString(3),
        Message = reader.GetString(4),
        PhotoUrl = reader.GetString(5),
        VideoUrl = reader.GetString(6),
        SortOrder = reader.GetInt32(7),
        IsActive = reader.GetBoolean(8),
        CreatedAt = reader.GetString(9),
        UpdatedAt = reader.GetString(10)
    };
}
