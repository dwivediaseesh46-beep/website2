using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Savior.BuildingBlocks.Auditing;
using Savior.BuildingBlocks.Modules;
using Savior.Infrastructure.Auditing;
using Savior.Infrastructure.Persistence;

namespace Savior.Infrastructure;

public sealed class InfrastructureModule : ISaviorModule
{
    public string Name => "Infrastructure";

    public IReadOnlyList<ModuleScript> Scripts =>
    [
        new(601, typeof(InfrastructureModule).Assembly, "Savior.Infrastructure.Scripts.001_audit_log.sql")
    ];

    public void RegisterServices(IServiceCollection services)
    {
        services.AddScoped<IAuditWriter, AuditLogWriter>();
        services.AddScoped<DatabaseBootstrapper>();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        // No HTTP endpoints; persistence + audit infrastructure only.
    }
}

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddSaviorInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddSingleton<IDatabaseConnectionFactory>(new NpgsqlConnectionFactory(connectionString));
        return services;
    }
}
