using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Savior.BuildingBlocks.Modules;
using Savior.Modules.Kpi.Data;
using Savior.Modules.Kpi.Endpoints;
using Savior.Modules.Kpi.Services;

namespace Savior.Modules.Kpi;

public sealed class KpiModule : ISaviorModule
{
    public string Name => "Kpi";

    public IReadOnlyList<ModuleScript> Scripts =>
    [
        new(1001, typeof(KpiModule).Assembly, "Savior.Modules.Kpi.Scripts.001_kpi_metrics.sql"),
        new(1002, typeof(KpiModule).Assembly, "Savior.Modules.Kpi.Scripts.002_kpi_targets.sql"),
        new(1003, typeof(KpiModule).Assembly, "Savior.Modules.Kpi.Scripts.003_kpi_results.sql"),
        new(1090, typeof(KpiModule).Assembly, "Savior.Modules.Kpi.Scripts.900_touch_triggers.sql")
    ];

    public void RegisterServices(IServiceCollection services)
    {
        services.AddScoped<KpiRepository>();
        services.AddScoped<IKpiStore>(sp => sp.GetRequiredService<KpiRepository>());
        services.AddScoped<KpiService>();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => KpiEndpoints.Map(endpoints);
}
