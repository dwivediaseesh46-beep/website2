using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Savior.BuildingBlocks.Modules;
using Savior.Modules.Users.Endpoints;
using Savior.Modules.Users.Services;

namespace Savior.Modules.Users;

public sealed class UsersModule : ISaviorModule
{
    public string Name => "Users";

    public IReadOnlyList<ModuleScript> Scripts =>
    [
        new(301, typeof(UsersModule).Assembly, "Savior.Modules.Users.Scripts.001_users_grid_indexes.sql")
    ];

    public void RegisterServices(IServiceCollection services)
    {
        services.AddScoped<AdminUserService>();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => AdminUserEndpoints.Map(endpoints);
}
