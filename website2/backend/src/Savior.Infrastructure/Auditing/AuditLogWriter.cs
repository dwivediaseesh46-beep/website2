using System.Text.Json;
using Microsoft.Extensions.Logging;
using Npgsql;
using Savior.BuildingBlocks.Auditing;
using Savior.Infrastructure.Persistence;

namespace Savior.Infrastructure.Auditing;

public sealed class AuditLogWriter : IAuditWriter
{
    private readonly IDatabaseConnectionFactory _factory;
    private readonly ILogger<AuditLogWriter> _logger;

    public AuditLogWriter(IDatabaseConnectionFactory factory, ILogger<AuditLogWriter> logger)
    {
        _factory = factory;
        _logger = logger;
    }

    public async Task WriteAsync(AuditEntry entry, CancellationToken cancellationToken = default)
    {
        try
        {
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(2));
            var ct = timeoutCts.Token;

            var now = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffffffZ");
            var meta = entry.Metadata is null ? "null" : JsonSerializer.Serialize(entry.Metadata);
            var id = Guid.NewGuid().ToString();

            await using var connection = await _factory.OpenConnectionAsync(ct);
            await using var command = connection.CreateCommand();
            command.CommandText = """
                INSERT INTO audit_log (id, action, entity, entity_id, actor_id, actor_role, ip, metadata, created_at,
                    tenant_id, client_browser, host, old_value, new_value, created_id, created_date, updated_id, updated_date)
                VALUES (@p1, @p2, @p3, @p4, @p5, @p6, @p7, @p8, @p9, @p10, @p11, @p12, @p13, @p14, @p5, @p15, @p5, @p15)
                """;
            command.Parameters.Add(new NpgsqlParameter("p1", id));
            command.Parameters.Add(new NpgsqlParameter("p2", entry.Action));
            command.Parameters.Add(new NpgsqlParameter("p3", entry.Entity));
            command.Parameters.Add(new NpgsqlParameter("p4", (object?)entry.EntityId ?? DBNull.Value));
            command.Parameters.Add(new NpgsqlParameter("p5", (object?)entry.ActorId ?? DBNull.Value));
            command.Parameters.Add(new NpgsqlParameter("p6", (object?)entry.ActorRole ?? DBNull.Value));
            command.Parameters.Add(new NpgsqlParameter("p7", (object?)entry.Ip ?? DBNull.Value));
            command.Parameters.Add(new NpgsqlParameter("p8", meta));
            command.Parameters.Add(new NpgsqlParameter("p9", now));
            command.Parameters.Add(new NpgsqlParameter("p10", (object?)entry.TenantId ?? DBNull.Value));
            command.Parameters.Add(new NpgsqlParameter("p11", (object?)entry.Browser ?? DBNull.Value));
            command.Parameters.Add(new NpgsqlParameter("p12", (object?)entry.Host ?? DBNull.Value));
            command.Parameters.Add(new NpgsqlParameter("p13", (object?)SerializeAny(entry.OldValue) ?? DBNull.Value));
            command.Parameters.Add(new NpgsqlParameter("p14", (object?)SerializeAny(entry.NewValue) ?? DBNull.Value));
            command.Parameters.Add(new NpgsqlParameter("p15", now));
            await command.ExecuteNonQueryAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "audit_log insert failed {Action} {Entity}", entry.Action, entry.Entity);
        }
    }

    private static string? SerializeAny(object? value) =>
        value is null ? null : JsonSerializer.Serialize(value);
}
