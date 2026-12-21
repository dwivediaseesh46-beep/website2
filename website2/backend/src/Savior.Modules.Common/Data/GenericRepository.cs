using System.Data;
using Npgsql;
using Savior.Infrastructure.Persistence;

namespace Savior.Modules.Common.Data;

public abstract class GenericRepository
{
    private readonly IDatabaseConnectionFactory _factory;

    protected GenericRepository(IDatabaseConnectionFactory factory) => _factory = factory;

    protected async Task<NpgsqlDataReader> ExecuteReaderAsync(string sql, params NpgsqlParameter[] parameters)
    {
        var connection = await _factory.OpenConnectionAsync();
        try
        {
            var command = connection.CreateCommand();
            command.CommandText = sql;
            if (parameters.Length > 0) command.Parameters.AddRange(parameters);
            return await command.ExecuteReaderAsync(CommandBehavior.CloseConnection);
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

    protected async Task ExecuteNonQueryAsync(string sql, params NpgsqlParameter[] parameters)
    {
        await using var connection = await _factory.OpenConnectionAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        if (parameters.Length > 0) command.Parameters.AddRange(parameters);
        await command.ExecuteNonQueryAsync();
    }

    protected async Task<T> ExecuteScalarAsync<T>(string sql, params NpgsqlParameter[] parameters)
    {
        await using var connection = await _factory.OpenConnectionAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        if (parameters.Length > 0) command.Parameters.AddRange(parameters);
        var result = await command.ExecuteScalarAsync();
        return result != null && result != DBNull.Value ? (T)result! : default!;
    }
}