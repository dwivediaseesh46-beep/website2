using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Savior.BuildingBlocks.Modules;
using Savior.Modules.Settings.Data;
using Savior.Modules.Settings.Endpoints;
using Savior.Modules.Settings.Services;

namespace Savior.Modules.Settings;

public sealed class SettingsModule : ISaviorModule
{
    public string Name => "Settings";

    public IReadOnlyList<ModuleScript> Scripts =>
    [
        new(401, typeof(SettingsModule).Assembly, "Savior.Modules.Settings.Scripts.001_app_meta.sql")
    ];

    public void RegisterServices(IServiceCollection services)
    {
        services.AddScoped<SettingsRepository>();
        services.AddScoped<ISettingsStore>(sp => sp.GetRequiredService<SettingsRepository>());
        services.AddScoped<SettingsService>();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => SettingsEndpoints.Map(endpoints);
}
