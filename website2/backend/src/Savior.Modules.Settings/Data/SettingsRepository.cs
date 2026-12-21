using Npgsql;
using Savior.Infrastructure.Persistence;
using Savior.Modules.Common.Data;

namespace Savior.Modules.Settings.Data;

public interface ISettingsStore
{
    Task<Dictionary<string, string>> GetSettingMapAsync(string prefix, CancellationToken cancellationToken = default);
    Task UpsertAsync(string key, string value, CancellationToken cancellationToken = default);
}

public sealed class SettingsRepository : GenericRepository, ISettingsStore
{
    public SettingsRepository(IDatabaseConnectionFactory factory) : base(factory) { }

    public async Task<Dictionary<string, string>> GetSettingMapAsync(string prefix, CancellationToken cancellationToken = default)
    {
        var result = new Dictionary<string, string>();
        var sql = "SELECT key, value FROM app_meta WHERE key LIKE @p1";
        await using var reader = await ExecuteReaderAsync(sql, new NpgsqlParameter("p1", prefix + "%"));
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
        var sql = """
            INSERT INTO app_meta (key, value) VALUES (@p1, @p2)
            ON CONFLICT(key) DO UPDATE SET value = excluded.value
            """;
        await ExecuteNonQueryAsync(sql, new NpgsqlParameter("p1", key), new NpgsqlParameter("p2", value));
    }
}