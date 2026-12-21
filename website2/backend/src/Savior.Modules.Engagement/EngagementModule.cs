using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Savior.BuildingBlocks.Modules;
using Savior.Modules.Engagement.Data;
using Savior.Modules.Engagement.Endpoints;
using Savior.Modules.Engagement.Services;

namespace Savior.Modules.Engagement;

public sealed class EngagementModule : ISaviorModule
{
    public string Name => "Engagement";

    public IReadOnlyList<ModuleScript> Scripts =>
    [
        new(1101, typeof(EngagementModule).Assembly, "Savior.Modules.Engagement.Scripts.001_surveys.sql"),
        new(1102, typeof(EngagementModule).Assembly, "Savior.Modules.Engagement.Scripts.002_polls.sql"),
        new(1103, typeof(EngagementModule).Assembly, "Savior.Modules.Engagement.Scripts.003_rewards_recognition.sql"),
        new(1104, typeof(EngagementModule).Assembly, "Savior.Modules.Engagement.Scripts.004_grievance_tickets.sql")
    ];

    public void RegisterServices(IServiceCollection services)
    {
        services.AddScoped<EngagementRepository>();
        services.AddScoped<IEngagementStore>(sp => sp.GetRequiredService<EngagementRepository>());
        services.AddScoped<EngagementService>();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => EngagementEndpoints.Map(endpoints);
}
