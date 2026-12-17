using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Savior.BuildingBlocks.Modules;
using Savior.Modules.CustomFields.Data;
using Savior.Modules.CustomFields.Endpoints;
using Savior.Modules.CustomFields.Services;

namespace Savior.Modules.CustomFields;

public sealed class CustomFieldsModule : ISaviorModule
{
    public string Name => "CustomFields";

    public IReadOnlyList<ModuleScript> Scripts =>
    [
        new(701, typeof(CustomFieldsModule).Assembly, "Savior.Modules.CustomFields.Scripts.001_custom_field_defs.sql"),
        new(702, typeof(CustomFieldsModule).Assembly, "Savior.Modules.CustomFields.Scripts.002_custom_field_values.sql"),
        new(703, typeof(CustomFieldsModule).Assembly, "Savior.Modules.CustomFields.Scripts.003_custom_field_defs_unique_index.sql"),
        new(790, typeof(CustomFieldsModule).Assembly, "Savior.Modules.CustomFields.Scripts.900_touch_triggers.sql")
    ];

    public void RegisterServices(IServiceCollection services)
    {
        services.AddScoped<CustomFieldRepository>();
        services.AddScoped<ICustomFieldStore>(sp => sp.GetRequiredService<CustomFieldRepository>());
        services.AddScoped<CustomFieldService>();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => CustomFieldEndpoints.Map(endpoints);
}
