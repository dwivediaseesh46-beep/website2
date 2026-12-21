using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Savior.BuildingBlocks.Modules;
using Savior.Modules.Visitors.Data;
using Savior.Modules.Visitors.Endpoints;
using Savior.Modules.Visitors.Services;

namespace Savior.Modules.Visitors;

public sealed class VisitorPassModule : ISaviorModule
{
    public string Name => "Visitors";

    public IReadOnlyList<ModuleScript> Scripts =>
    [
        new(1001, typeof(VisitorPassModule).Assembly, "Savior.Modules.Visitors.Scripts.001_visitor_passes.sql")
    ];

    public void RegisterServices(IServiceCollection services)
    {
        services.AddScoped<VisitorPassRepository>();
        services.AddScoped<IVisitorPassStore>(sp => sp.GetRequiredService<VisitorPassRepository>());
        services.AddScoped<VisitorPassService>();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => VisitorPassEndpoints.Map(endpoints);
}
