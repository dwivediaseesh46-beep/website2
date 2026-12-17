using Npgsql;
using Savior.BuildingBlocks.Common;
using Savior.BuildingBlocks.Tenancy;
using Savior.Infrastructure.Persistence;
using Savior.Modules.CustomFields.Domain;

namespace Savior.Modules.CustomFields.Data;

public interface ICustomFieldStore
{
    Task<List<CustomFieldDef>> ListDefsAsync(string target, string tenantId, CancellationToken cancellationToken = default);
    Task<List<CustomFieldDef>> ListAllDefsAsync(string tenantId, CancellationToken cancellationToken = default);
    Task<CustomFieldDef?> GetDefAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<CustomFieldDef> CreateAsync(CustomFieldDef def, string actorId, CancellationToken cancellationToken = default);
    Task<CustomFieldDef> UpdateAsync(CustomFieldDef def, string actorId, CancellationToken cancellationToken = default);
    Task SoftDeleteAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default);

    Task<List<CustomFieldValue>> ListValuesAsync(string entityType, string entityId, string tenantId, CancellationToken cancellationToken = default);
    Task UpsertValueAsync(CustomFieldValue value, string actorId, CancellationToken cancellationToken = default);
}

public sealed class CustomFieldRepository : ICustomFieldStore
{
    private const string DefSelect = """
        SELECT id, label, key, type, required, options, placeholder, sort_order, is_active, target,
            tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at, updated_at, deleted_at
        FROM custom_field_defs
        """;

    private const string ValueSelect = """
        SELECT id, field_key, entity_type, entity_id, value, tenant_id, COALESCE(created_id, ''), created_date
        FROM custom_field_values
        """;

    private readonly IDatabaseConnectionFactory _factory;

    public CustomFieldRepository(IDatabaseConnectionFactory factory) => _factory = factory;

    public async Task<List<CustomFieldDef>> ListDefsAsync(string target, string tenantId, CancellationToken cancellationToken = default)
    {
        var defs = new List<CustomFieldDef>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = DefSelect + " WHERE target = @p1 AND tenant_id = @p2 AND deleted_at IS NULL ORDER BY sort_order ASC, created_at ASC";
        command.Parameters.Add(new NpgsqlParameter("p1", target));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            defs.Add(ReadDef(reader));
        return defs;
    }

    public async Task<List<CustomFieldDef>> ListAllDefsAsync(string tenantId, CancellationToken cancellationToken = default)
    {
        var defs = new List<CustomFieldDef>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = DefSelect + " WHERE tenant_id = @p1 AND deleted_at IS NULL ORDER BY target ASC, sort_order ASC, created_at ASC";
        command.Parameters.Add(new NpgsqlParameter("p1", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            defs.Add(ReadDef(reader));
        return defs;
    }

    public async Task<CustomFieldDef?> GetDefAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = DefSelect + " WHERE id = @p1 AND tenant_id = @p2 AND deleted_at IS NULL";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadDef(reader) : null;
    }

    public async Task<CustomFieldDef> CreateAsync(CustomFieldDef def, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(def.TenantId);
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        var newId = Guid.NewGuid().ToString();

        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO custom_field_defs (id, label, key, type, required, options, placeholder, sort_order, is_active, target,
                tenant_id, created_id, updated_id, created_date, updated_date, created_at, updated_at)
            VALUES (@p1, @p2, @p3, @p4, @p5, @p6, @p7, @p8, @p9, @p10, @p11, @p12, @p12, @p13, @p13, @p14, @p14)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(newId)));
        command.Parameters.Add(new NpgsqlParameter("p2", def.Label));
        command.Parameters.Add(new NpgsqlParameter("p3", def.Key));
        command.Parameters.Add(new NpgsqlParameter("p4", def.Type));
        command.Parameters.Add(new NpgsqlParameter("p5", def.Required));
        command.Parameters.Add(new NpgsqlParameter("p6", System.Text.Json.JsonSerializer.Serialize(def.Options)));
        command.Parameters.Add(new NpgsqlParameter("p7", def.Placeholder));
        command.Parameters.Add(new NpgsqlParameter("p8", def.SortOrder));
        command.Parameters.Add(new NpgsqlParameter("p9", def.IsActive));
        command.Parameters.Add(new NpgsqlParameter("p10", def.Target));
        command.Parameters.Add(new NpgsqlParameter("p11", tenantId));
        command.Parameters.Add(new NpgsqlParameter("p12", actorId));
        command.Parameters.Add(new NpgsqlParameter("p13", now));
        command.Parameters.Add(new NpgsqlParameter("p14", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);

        def.Id = newId;
        def.TenantId = tenantId;
        def.CreatedId = actorId;
        def.UpdatedId = actorId;
        def.CreatedDate = nowText;
        def.UpdatedDate = nowText;
        def.CreatedAt = nowText;
        def.UpdatedAt = nowText;
        return def;
    }

    public async Task<CustomFieldDef> UpdateAsync(CustomFieldDef def, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(def.TenantId);
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);

        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE custom_field_defs SET label = @p2, key = @p3, type = @p4, required = @p5, options = @p6,
                placeholder = @p7, sort_order = @p8, is_active = @p9, target = @p10,
                updated_id = @p11, updated_date = @p12, updated_at = @p13
            WHERE id = @p1 AND tenant_id = @p14 AND deleted_at IS NULL
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(def.Id)));
        command.Parameters.Add(new NpgsqlParameter("p2", def.Label));
        command.Parameters.Add(new NpgsqlParameter("p3", def.Key));
        command.Parameters.Add(new NpgsqlParameter("p4", def.Type));
        command.Parameters.Add(new NpgsqlParameter("p5", def.Required));
        command.Parameters.Add(new NpgsqlParameter("p6", System.Text.Json.JsonSerializer.Serialize(def.Options)));
        command.Parameters.Add(new NpgsqlParameter("p7", def.Placeholder));
        command.Parameters.Add(new NpgsqlParameter("p8", def.SortOrder));
        command.Parameters.Add(new NpgsqlParameter("p9", def.IsActive));
        command.Parameters.Add(new NpgsqlParameter("p10", def.Target));
        command.Parameters.Add(new NpgsqlParameter("p11", actorId));
        command.Parameters.Add(new NpgsqlParameter("p12", now));
        command.Parameters.Add(new NpgsqlParameter("p13", nowText));
        command.Parameters.Add(new NpgsqlParameter("p14", tenantId));
        await command.ExecuteNonQueryAsync(cancellationToken);

        def.TenantId = tenantId;
        def.UpdatedId = actorId;
        def.UpdatedDate = nowText;
        def.UpdatedAt = nowText;
        return def;
    }

    public async Task SoftDeleteAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return;
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);

        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE custom_field_defs SET deleted_at = @p2, updated_id = @p3, updated_date = @p4, updated_at = @p5
            WHERE id = @p1 AND tenant_id = @p6 AND deleted_at IS NULL
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", now));
        command.Parameters.Add(new NpgsqlParameter("p3", actorId));
        command.Parameters.Add(new NpgsqlParameter("p4", now));
        command.Parameters.Add(new NpgsqlParameter("p5", nowText));
        command.Parameters.Add(new NpgsqlParameter("p6", TenantContext.TenantOrDefault(tenantId)));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<List<CustomFieldValue>> ListValuesAsync(string entityType, string entityId, string tenantId, CancellationToken cancellationToken = default)
    {
        var values = new List<CustomFieldValue>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = ValueSelect + " WHERE entity_type = @p1 AND entity_id = @p2 AND tenant_id = @p3 ORDER BY id ASC";
        command.Parameters.Add(new NpgsqlParameter("p1", entityType));
        command.Parameters.Add(new NpgsqlParameter("p2", entityId));
        command.Parameters.Add(new NpgsqlParameter("p3", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            values.Add(ReadValue(reader));
        return values;
    }

    public async Task UpsertValueAsync(CustomFieldValue value, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(value.TenantId);
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);

        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO custom_field_values (id, field_key, entity_type, entity_id, value, tenant_id, created_id, created_date)
            VALUES (@p1, @p2, @p3, @p4, @p5, @p6, @p7, @p8)
            ON CONFLICT (field_key, entity_type, entity_id, tenant_id) DO UPDATE SET value = @p5, created_id = @p7, created_date = @p8
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.NewGuid().ToString()));
        command.Parameters.Add(new NpgsqlParameter("p2", value.FieldKey));
        command.Parameters.Add(new NpgsqlParameter("p3", value.EntityType));
        command.Parameters.Add(new NpgsqlParameter("p4", value.EntityId));
        command.Parameters.Add(new NpgsqlParameter("p5", value.Value));
        command.Parameters.Add(new NpgsqlParameter("p6", tenantId));
        command.Parameters.Add(new NpgsqlParameter("p7", actorId));
        command.Parameters.Add(new NpgsqlParameter("p8", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static CustomFieldDef ReadDef(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0).ToString(),
        Label = reader.GetString(1),
        Key = reader.GetString(2),
        Type = reader.GetString(3),
        Required = reader.GetBoolean(4),
        Options = reader.IsDBNull(5) ? new List<string>() : ParseOptions(reader.GetString(5)),
        Placeholder = reader.IsDBNull(6) ? "" : reader.GetString(6),
        SortOrder = reader.GetInt32(7),
        IsActive = reader.GetBoolean(8),
        Target = reader.GetString(9),
        TenantId = reader.GetString(10),
        CreatedId = reader.GetString(11),
        UpdatedId = reader.GetString(12),
        CreatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(13)),
        UpdatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(14)),
        CreatedAt = reader.GetString(15),
        UpdatedAt = reader.GetString(16),
        DeletedAt = reader.IsDBNull(17) ? null : TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(17))
    };

    private static CustomFieldValue ReadValue(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0).ToString(),
        FieldKey = reader.GetString(1),
        EntityType = reader.GetString(2),
        EntityId = reader.GetString(3),
        Value = reader.GetString(4),
        TenantId = reader.GetString(5),
        CreatedId = reader.GetString(6),
        CreatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(7))
    };

    private static List<string> ParseOptions(string json)
    {
        try
        {
            var doc = System.Text.Json.JsonDocument.Parse(json);
            return doc.RootElement.EnumerateArray().Select(e => e.GetString() ?? "").ToList();
        }
        catch
        {
            return new List<string>();
        }
    }
}
