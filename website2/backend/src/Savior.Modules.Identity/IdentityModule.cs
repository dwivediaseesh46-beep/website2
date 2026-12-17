using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Savior.BuildingBlocks.Authorization;
using Savior.BuildingBlocks.Modules;
using Savior.Modules.Identity.Data;
using Savior.Modules.Identity.Endpoints;
using Savior.Modules.Identity.Services;

namespace Savior.Modules.Identity;

public sealed class IdentityModule : ISaviorModule
{
    public string Name => "Identity";

    public IReadOnlyList<ModuleScript> Scripts =>
    [
        new(101, typeof(IdentityModule).Assembly, "Savior.Modules.Identity.Scripts.001_extensions_and_users.sql"),
        new(102, typeof(IdentityModule).Assembly, "Savior.Modules.Identity.Scripts.002_sessions.sql"),
        new(103, typeof(IdentityModule).Assembly, "Savior.Modules.Identity.Scripts.003_users_enterprise_migrations.sql"),
        new(190, typeof(IdentityModule).Assembly, "Savior.Modules.Identity.Scripts.900_touch_triggers.sql")
    ];

    public void RegisterServices(IServiceCollection services)
    {
        services.AddScoped<UserRepository>();
        services.AddScoped<IUserStore>(sp => sp.GetRequiredService<UserRepository>());
        services.AddScoped<SessionRepository>();
        services.AddScoped<ISessionStore>(sp => sp.GetRequiredService<SessionRepository>());
        services.AddScoped<ISessionUserResolver, SessionUserResolver>();
        services.AddScoped<AuthService>();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => AuthEndpoints.Map(endpoints);
}
