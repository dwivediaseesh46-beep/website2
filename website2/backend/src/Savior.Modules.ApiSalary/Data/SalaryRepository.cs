using Npgsql;
using Savior.BuildingBlocks.Common;
using Savior.BuildingBlocks.Tenancy;
using Savior.Infrastructure.Persistence;
using Savior.Modules.ApiSalary.Domain;

namespace Savior.Modules.ApiSalary.Data;

public interface ISalaryStore
{
    Task<List<SalaryStructure>> ListStructuresAsync(string tenantId, bool includeInactive = false, CancellationToken cancellationToken = default);
    Task<SalaryStructure?> GetStructureAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<SalaryStructure> CreateStructureAsync(SalaryStructure structure, string actorId, CancellationToken cancellationToken = default);
    Task<SalaryStructure> UpdateStructureAsync(SalaryStructure structure, string actorId, CancellationToken cancellationToken = default);
    Task SoftDeleteStructureAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default);

    Task<List<SalaryComponent>> ListComponentsAsync(string structureId, string tenantId, CancellationToken cancellationToken = default);
    Task<SalaryComponent?> GetComponentAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<SalaryComponent> CreateComponentAsync(SalaryComponent component, string actorId, CancellationToken cancellationToken = default);
    Task<SalaryComponent> UpdateComponentAsync(SalaryComponent component, string actorId, CancellationToken cancellationToken = default);
    Task SoftDeleteComponentAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default);

    Task<List<PayrollRun>> ListPayrollRunsAsync(string tenantId, CancellationToken cancellationToken = default);
    Task<PayrollRun?> GetPayrollRunAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<PayrollRun> CreatePayrollRunAsync(PayrollRun run, string actorId, CancellationToken cancellationToken = default);
}

public sealed class SalaryRepository : ISalaryStore
{
    private const string StructureSelect = """
        SELECT id, code, name, description, basic_salary, currency, is_active,
            tenant_id, COALESCE(created_id, ''), COALESCE(updated_id, ''), created_date, updated_date, created_at, updated_at, deleted_at
        FROM salary_structures
        """;

    private const string ComponentSelect = """
        SELECT id, structure_id, component_type, component_name, amount_type, value, is_active,
            tenant_id, COALESCE(created_id, ''), created_date
        FROM salary_components
        """;

    private const string PayrollSelect = """
        SELECT id, period, status, total_gross, total_deductions, total_net, employee_count, tenant_id, COALESCE(created_id, ''), created_date
        FROM payroll_runs
        """;

    private readonly IDatabaseConnectionFactory _factory;

    public SalaryRepository(IDatabaseConnectionFactory factory) => _factory = factory;

    public async Task<List<SalaryStructure>> ListStructuresAsync(string tenantId, bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        var structures = new List<SalaryStructure>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        var sql = StructureSelect + " WHERE tenant_id = @p1 AND deleted_at IS NULL";
        if (!includeInactive) sql += " AND is_active = true";
        sql += " ORDER BY code ASC";
        command.CommandText = sql;
        command.Parameters.Add(new NpgsqlParameter("p1", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            structures.Add(ReadStructure(reader));
        return structures;
    }

    public async Task<SalaryStructure?> GetStructureAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = StructureSelect + " WHERE id = @p1 AND tenant_id = @p2 AND deleted_at IS NULL";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadStructure(reader) : null;
    }

    public async Task<SalaryStructure> CreateStructureAsync(SalaryStructure structure, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(structure.TenantId);
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        var newId = Guid.NewGuid().ToString();

        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO salary_structures (id, code, name, description, basic_salary, currency, is_active,
                tenant_id, created_id, updated_id, created_date, updated_date, created_at, updated_at)
            VALUES (@p1, @p2, @p3, @p4, @p5, @p6, @p7, @p8, @p9, @p9, @p10, @p10, @p11, @p11)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(newId)));
        command.Parameters.Add(new NpgsqlParameter("p2", structure.Code));
        command.Parameters.Add(new NpgsqlParameter("p3", structure.Name));
        command.Parameters.Add(new NpgsqlParameter("p4", structure.Description));
        command.Parameters.Add(new NpgsqlParameter("p5", structure.BasicSalary));
        command.Parameters.Add(new NpgsqlParameter("p6", structure.Currency));
        command.Parameters.Add(new NpgsqlParameter("p7", structure.IsActive));
        command.Parameters.Add(new NpgsqlParameter("p8", tenantId));
        command.Parameters.Add(new NpgsqlParameter("p9", actorId));
        command.Parameters.Add(new NpgsqlParameter("p10", now));
        command.Parameters.Add(new NpgsqlParameter("p11", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);

        structure.Id = newId;
        structure.TenantId = tenantId;
        structure.CreatedId = actorId;
        structure.UpdatedId = actorId;
        structure.CreatedDate = nowText;
        structure.UpdatedDate = nowText;
        structure.CreatedAt = nowText;
        structure.UpdatedAt = nowText;
        return structure;
    }

    public async Task<SalaryStructure> UpdateStructureAsync(SalaryStructure structure, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(structure.TenantId);
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);

        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE salary_structures SET code = @p2, name = @p3, description = @p4, basic_salary = @p5,
                currency = @p6, is_active = @p7, updated_id = @p8, updated_date = @p9, updated_at = @p9
            WHERE id = @p1 AND tenant_id = @p10 AND deleted_at IS NULL
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(structure.Id)));
        command.Parameters.Add(new NpgsqlParameter("p2", structure.Code));
        command.Parameters.Add(new NpgsqlParameter("p3", structure.Name));
        command.Parameters.Add(new NpgsqlParameter("p4", structure.Description));
        command.Parameters.Add(new NpgsqlParameter("p5", structure.BasicSalary));
        command.Parameters.Add(new NpgsqlParameter("p6", structure.Currency));
        command.Parameters.Add(new NpgsqlParameter("p7", structure.IsActive));
        command.Parameters.Add(new NpgsqlParameter("p8", actorId));
        command.Parameters.Add(new NpgsqlParameter("p9", now));
        command.Parameters.Add(new NpgsqlParameter("p10", nowText));
        command.Parameters.Add(new NpgsqlParameter("p11", tenantId));
        await command.ExecuteNonQueryAsync(cancellationToken);

        structure.TenantId = tenantId;
        structure.UpdatedId = actorId;
        structure.UpdatedDate = nowText;
        structure.UpdatedAt = nowText;
        return structure;
    }

    public async Task SoftDeleteStructureAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return;
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);

        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE salary_structures SET deleted_at = @p2, updated_id = @p3, updated_date = @p4, updated_at = @p4
            WHERE id = @p1 AND tenant_id = @p5 AND deleted_at IS NULL
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", now));
        command.Parameters.Add(new NpgsqlParameter("p3", actorId));
        command.Parameters.Add(new NpgsqlParameter("p4", now));
        command.Parameters.Add(new NpgsqlParameter("p5", nowText));
        command.Parameters.Add(new NpgsqlParameter("p6", TenantContext.TenantOrDefault(tenantId)));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<List<SalaryComponent>> ListComponentsAsync(string structureId, string tenantId, CancellationToken cancellationToken = default)
    {
        var components = new List<SalaryComponent>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = ComponentSelect + " WHERE structure_id = @p1 AND tenant_id = @p2 ORDER BY component_name ASC";
        command.Parameters.Add(new NpgsqlParameter("p1", structureId));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            components.Add(ReadComponent(reader));
        return components;
    }

    public async Task<SalaryComponent?> GetComponentAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = ComponentSelect + " WHERE id = @p1 AND tenant_id = @p2";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadComponent(reader) : null;
    }

    public async Task<SalaryComponent> CreateComponentAsync(SalaryComponent component, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(component.TenantId);
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        var newId = Guid.NewGuid().ToString();

        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO salary_components (id, structure_id, component_type, component_name, amount_type, value, is_active, tenant_id, created_id, created_date)
            VALUES (@p1, @p2, @p3, @p4, @p5, @p6, @p7, @p8, @p9, @p10)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(newId)));
        command.Parameters.Add(new NpgsqlParameter("p2", component.StructureId));
        command.Parameters.Add(new NpgsqlParameter("p3", component.ComponentType));
        command.Parameters.Add(new NpgsqlParameter("p4", component.ComponentName));
        command.Parameters.Add(new NpgsqlParameter("p5", component.AmountType));
        command.Parameters.Add(new NpgsqlParameter("p6", component.Value));
        command.Parameters.Add(new NpgsqlParameter("p7", component.IsActive));
        command.Parameters.Add(new NpgsqlParameter("p8", tenantId));
        command.Parameters.Add(new NpgsqlParameter("p9", actorId));
        command.Parameters.Add(new NpgsqlParameter("p10", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);

        component.Id = newId;
        component.TenantId = tenantId;
        component.CreatedId = actorId;
        component.CreatedDate = nowText;
        return component;
    }

    public async Task<SalaryComponent> UpdateComponentAsync(SalaryComponent component, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(component.TenantId);

        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE salary_components SET component_type = @p2, component_name = @p3, amount_type = @p4, value = @p5, is_active = @p6
            WHERE id = @p1 AND tenant_id = @p7
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(component.Id)));
        command.Parameters.Add(new NpgsqlParameter("p2", component.ComponentType));
        command.Parameters.Add(new NpgsqlParameter("p3", component.ComponentName));
        command.Parameters.Add(new NpgsqlParameter("p4", component.AmountType));
        command.Parameters.Add(new NpgsqlParameter("p5", component.Value));
        command.Parameters.Add(new NpgsqlParameter("p6", component.IsActive));
        command.Parameters.Add(new NpgsqlParameter("p7", tenantId));
        await command.ExecuteNonQueryAsync(cancellationToken);

        component.TenantId = tenantId;
        return component;
    }

    public async Task SoftDeleteComponentAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM salary_components WHERE id = @p1 AND tenant_id = @p2";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<List<PayrollRun>> ListPayrollRunsAsync(string tenantId, CancellationToken cancellationToken = default)
    {
        var runs = new List<PayrollRun>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = PayrollSelect + " WHERE tenant_id = @p1 ORDER BY period DESC";
        command.Parameters.Add(new NpgsqlParameter("p1", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            runs.Add(ReadPayrollRun(reader));
        return runs;
    }

    public async Task<PayrollRun?> GetPayrollRunAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = PayrollSelect + " WHERE id = @p1 AND tenant_id = @p2";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", TenantContext.TenantOrDefault(tenantId)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadPayrollRun(reader) : null;
    }

    public async Task<PayrollRun> CreatePayrollRunAsync(PayrollRun run, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(run.TenantId);
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        var newId = Guid.NewGuid().ToString();

        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO payroll_runs (id, period, status, total_gross, total_deductions, total_net, employee_count, tenant_id, created_id, created_date)
            VALUES (@p1, @p2, @p3, @p4, @p5, @p6, @p7, @p8, @p9, @p10)
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(newId)));
        command.Parameters.Add(new NpgsqlParameter("p2", run.Period));
        command.Parameters.Add(new NpgsqlParameter("p3", run.Status));
        command.Parameters.Add(new NpgsqlParameter("p4", run.TotalGross));
        command.Parameters.Add(new NpgsqlParameter("p5", run.TotalDeductions));
        command.Parameters.Add(new NpgsqlParameter("p6", run.TotalNet));
        command.Parameters.Add(new NpgsqlParameter("p7", run.EmployeeCount));
        command.Parameters.Add(new NpgsqlParameter("p8", tenantId));
        command.Parameters.Add(new NpgsqlParameter("p9", actorId));
        command.Parameters.Add(new NpgsqlParameter("p10", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);

        run.Id = newId;
        run.TenantId = tenantId;
        run.CreatedId = actorId;
        run.CreatedDate = nowText;
        return run;
    }

    private static SalaryStructure ReadStructure(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0).ToString(),
        Code = reader.GetString(1),
        Name = reader.GetString(2),
        Description = reader.GetString(3),
        BasicSalary = reader.GetDecimal(4),
        Currency = reader.GetString(5),
        IsActive = reader.GetBoolean(6),
        TenantId = reader.GetString(7),
        CreatedId = reader.GetString(8),
        UpdatedId = reader.GetString(9),
        CreatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(10)),
        UpdatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(11)),
        CreatedAt = reader.GetString(12),
        UpdatedAt = reader.GetString(13),
        DeletedAt = reader.IsDBNull(14) ? null : TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(14))
    };

    private static SalaryComponent ReadComponent(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0).ToString(),
        StructureId = reader.GetString(1),
        ComponentType = reader.GetString(2),
        ComponentName = reader.GetString(3),
        AmountType = reader.GetString(4),
        Value = reader.GetDecimal(5),
        IsActive = reader.GetBoolean(6),
        TenantId = reader.GetString(7),
        CreatedId = reader.GetString(8),
        CreatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(9))
    };

    private static PayrollRun ReadPayrollRun(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0).ToString(),
        Period = reader.GetString(1),
        Status = reader.GetString(2),
        TotalGross = reader.GetDecimal(3),
        TotalDeductions = reader.GetDecimal(4),
        TotalNet = reader.GetDecimal(5),
        EmployeeCount = reader.GetInt32(6),
        TenantId = reader.GetString(7),
        CreatedId = reader.GetString(8),
        CreatedDate = TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(9))
    };
}
