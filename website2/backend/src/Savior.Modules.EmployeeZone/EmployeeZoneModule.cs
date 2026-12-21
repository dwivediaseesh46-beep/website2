using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Savior.BuildingBlocks.Modules;
using Savior.Modules.EmployeeZone.Data;
using Savior.Modules.EmployeeZone.Endpoints;

namespace Savior.Modules.EmployeeZone;

public sealed class EmployeeZoneModule : ISaviorModule
{
    public string Name => "EmployeeZone";

    public IReadOnlyList<ModuleScript> Scripts =>
    [
        new(1, typeof(EmployeeZoneModule).Assembly, "Savior.Modules.EmployeeZone.Scripts.001_employee_media.sql"),
        new(2, typeof(EmployeeZoneModule).Assembly, "Savior.Modules.EmployeeZone.Scripts.002_vacancies.sql")
    ];

    public void RegisterServices(IServiceCollection services)
    {
        services.AddScoped<EmployeeMediaRepository>();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => EmployeeZoneEndpoints.Map(endpoints);
}