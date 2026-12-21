using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using Savior.BuildingBlocks.Modules;
using Savior.Infrastructure.Persistence;

namespace Savior.Api.Services;

public sealed class DatabaseScriptRunner
{
    private readonly ILogger<DatabaseScriptRunner> _logger;
    private readonly string _backendSrcPath;

    public DatabaseScriptRunner(ILogger<DatabaseScriptRunner> logger, string backendSrcPath)
    {
        _logger = logger;
        _backendSrcPath = backendSrcPath;
    }

    public async Task RunAllModuleScriptsAsync(IDatabaseConnectionFactory factory, CancellationToken ct = default)
    {
        var scriptFiles = DiscoverSqlScripts();
        if (scriptFiles.Count == 0)
        {
            _logger.LogInformation("No SQL script files found in module Scripts folders.");
            return;
        }

        _logger.LogInformation("Found {Count} SQL script files across module Scripts folders.", scriptFiles.Count);

        await using var connection = await factory.OpenConnectionAsync(ct);

        foreach (var (moduleName, filePath, order) in scriptFiles)
        {
            string sql;
            try
            {
                sql = await System.IO.File.ReadAllTextAsync(filePath, ct);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to read SQL script {FilePath} from module {Module}, skipped.", filePath, moduleName);
                continue;
            }

            try
            {
                await using var command = connection.CreateCommand();
                command.CommandText = sql;
                await command.ExecuteNonQueryAsync(ct);
                _logger.LogInformation("Applied SQL script {FilePath} (order {Order}) from module {Module}", filePath, order, moduleName);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "SQL script {FilePath} ({Module}) failed; continuing.", filePath, moduleName);
            }
        }
    }

    private List<(string ModuleName, string FilePath, int Order)> DiscoverSqlScripts()
    {
        var result = new List<(string ModuleName, string FilePath, int Order)>();

        if (!Directory.Exists(_backendSrcPath))
        {
            _logger.LogWarning("Backend src path {Path} does not exist, skipping script discovery.", _backendSrcPath);
            return result;
        }

        var moduleDirs = Directory.GetDirectories(_backendSrcPath, "Savior.Modules.*");
        foreach (var moduleDir in moduleDirs)
        {
            var moduleName = Path.GetFileName(moduleDir);
            var scriptsDir = Path.Combine(moduleDir, "Scripts");
            if (!Directory.Exists(scriptsDir)) continue;

            var sqlFiles = Directory.GetFiles(scriptsDir, "*.sql");
            foreach (var sqlFile in sqlFiles)
            {
                var order = ExtractOrder(Path.GetFileName(sqlFile));
                result.Add((moduleName, sqlFile, order));
            }
        }

        return result.OrderBy(s => s.Order).ThenBy(s => s.FilePath, StringComparer.Ordinal).ToList();
    }

    private static int ExtractOrder(string fileName)
    {
        var match = Regex.Match(fileName, @"^(\d+)_");
        return match.Success ? int.Parse(match.Groups[1].Value) : int.MaxValue;
    }
}
