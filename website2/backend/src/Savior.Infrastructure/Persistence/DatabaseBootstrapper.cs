using Microsoft.Extensions.Logging;
using Savior.BuildingBlocks.Modules;

namespace Savior.Infrastructure.Persistence;

public sealed class DatabaseBootstrapper
{
    private readonly IDatabaseConnectionFactory _factory;
    private readonly IReadOnlyList<ISaviorModule> _modules;
    private readonly ILogger<DatabaseBootstrapper> _logger;

    public DatabaseBootstrapper(
        IDatabaseConnectionFactory factory,
        IEnumerable<ISaviorModule> modules,
        ILogger<DatabaseBootstrapper> logger)
    {
        _factory = factory;
        _modules = modules.ToList();
        _logger = logger;
    }

    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        var scripts = _modules
            .SelectMany(m => m.Scripts.Select(s => (Module: m.Name, s.Order, s.Assembly, s.ResourceName)))
            .OrderBy(s => s.Order)
            .ToList();

        foreach (var (module, _, assembly, resourceName) in scripts)
        {
            await using var stream = assembly.GetManifestResourceStream(resourceName);
            if (stream is null)
            {
                _logger.LogWarning("SQL script {Resource} of module {Module} not found, skipped", resourceName, module);
                continue;
            }
            string sql;
            using (var reader = new StreamReader(stream))
                sql = await reader.ReadToEndAsync(cancellationToken);

            try
            {
                await using var command = connection.CreateCommand();
                command.CommandText = sql;
                await command.ExecuteNonQueryAsync(cancellationToken);
                _logger.LogInformation("Applied SQL script {Resource} ({Module})", resourceName, module);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "SQL script {Resource} ({Module}) failed; continuing (legacy Go behavior logs schema warnings and continues)", resourceName, module);
            }
        }
    }
}
