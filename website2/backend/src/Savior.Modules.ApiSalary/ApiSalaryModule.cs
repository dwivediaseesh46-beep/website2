using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Savior.BuildingBlocks.Modules;
using Savior.Modules.ApiSalary.Data;
using Savior.Modules.ApiSalary.Endpoints;
using Savior.Modules.ApiSalary.Services;

namespace Savior.Modules.ApiSalary;

public sealed class ApiSalaryModule : ISaviorModule
{
    public string Name => "ApiSalary";

    public IReadOnlyList<ModuleScript> Scripts =>
    [
        new(901, typeof(ApiSalaryModule).Assembly, "Savior.Modules.ApiSalary.Scripts.001_salary_structures.sql"),
        new(902, typeof(ApiSalaryModule).Assembly, "Savior.Modules.ApiSalary.Scripts.002_salary_components.sql"),
        new(903, typeof(ApiSalaryModule).Assembly, "Savior.Modules.ApiSalary.Scripts.003_payroll_runs.sql"),
        new(990, typeof(ApiSalaryModule).Assembly, "Savior.Modules.ApiSalary.Scripts.900_touch_triggers.sql")
    ];

    public void RegisterServices(IServiceCollection services)
    {
        services.AddScoped<SalaryRepository>();
        services.AddScoped<ISalaryStore>(sp => sp.GetRequiredService<SalaryRepository>());
        services.AddScoped<SalaryService>();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => SalaryEndpoints.Map(endpoints);
}
