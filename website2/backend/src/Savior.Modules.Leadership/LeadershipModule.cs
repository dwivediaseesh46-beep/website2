using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Savior.BuildingBlocks.Modules;
using Savior.Modules.Leadership.Data;
using Savior.Modules.Leadership.Endpoints;
using Savior.Modules.Leadership.Services;

namespace Savior.Modules.Leadership;

public sealed class LeadershipModule : ISaviorModule
{
    public string Name => "Leadership";

    public IReadOnlyList<ModuleScript> Scripts =>
    [
        new(501, typeof(LeadershipModule).Assembly, "Savior.Modules.Leadership.Scripts.001_leadership_team.sql"),
        new(590, typeof(LeadershipModule).Assembly, "Savior.Modules.Leadership.Scripts.900_touch_triggers.sql")
    ];

    public void RegisterServices(IServiceCollection services)
    {
        services.AddScoped<LeadershipRepository>();
        services.AddScoped<ILeadershipStore>(sp => sp.GetRequiredService<LeadershipRepository>());
        services.AddScoped<LeadershipService>();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => LeadershipEndpoints.Map(endpoints);
}
