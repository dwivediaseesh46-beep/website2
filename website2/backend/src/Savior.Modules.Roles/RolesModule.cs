using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Savior.BuildingBlocks.Modules;
using Savior.Modules.Roles.Data;
using Savior.Modules.Roles.Endpoints;
using Savior.Modules.Roles.Services;

namespace Savior.Modules.Roles;

public sealed class RolesModule : ISaviorModule
{
    public string Name => "Roles";

    public IReadOnlyList<ModuleScript> Scripts =>
    [
        new(201, typeof(RolesModule).Assembly, "Savior.Modules.Roles.Scripts.001_roles_table.sql"),
        new(202, typeof(RolesModule).Assembly, "Savior.Modules.Roles.Scripts.002_roles_enterprise_migrations.sql"),
        new(203, typeof(RolesModule).Assembly, "Savior.Modules.Roles.Scripts.003_seed_system_roles.sql"),
        new(290, typeof(RolesModule).Assembly, "Savior.Modules.Roles.Scripts.900_touch_triggers.sql")
    ];

    public void RegisterServices(IServiceCollection services)
    {
        services.AddScoped<RoleRepository>();
        services.AddScoped<IRoleStore>(sp => sp.GetRequiredService<RoleRepository>());
        services.AddScoped<IRoleCatalog>(sp => sp.GetRequiredService<RoleRepository>());
        services.AddScoped<RoleService>();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => RoleEndpoints.Map(endpoints);
}
