using Npgsql;
using Savior.Infrastructure.Persistence;

namespace Savior.Modules.Settings.Data;

public interface ISettingsStore
{
    Task<Dictionary<string, string>> GetSettingMapAsync(string prefix, CancellationToken cancellationToken = default);
    Task UpsertAsync(string key, string value, CancellationToken cancellationToken = default);
}

public sealed class SettingsRepository : ISettingsStore
{
    private readonly IDatabaseConnectionFactory _factory;

    public SettingsRepository(IDatabaseConnectionFactory factory) => _factory = factory;

    public async Task<Dictionary<string, string>> GetSettingMapAsync(string prefix, CancellationToken cancellationToken = default)
    {
        var result = new Dictionary<string, string>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT key, value FROM app_meta WHERE key LIKE @p1";
        command.Parameters.Add(new NpgsqlParameter("p1", prefix + "%"));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var key = reader.GetString(0);
            if (prefix.Length > 0 && key.StartsWith(prefix, StringComparison.Ordinal))
                key = key[prefix.Length..];
            result[key] = reader.GetString(1);
        }
        return result;
    }

    public async Task UpsertAsync(string key, string value, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO app_meta (key, value) VALUES (@p1, @p2)
            ON CONFLICT(key) DO UPDATE SET value = excluded.value
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", key));
        command.Parameters.Add(new NpgsqlParameter("p2", value));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
