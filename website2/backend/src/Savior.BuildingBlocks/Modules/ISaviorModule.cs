using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Savior.BuildingBlocks.Modules;

public sealed record ModuleScript(int Order, Assembly Assembly, string ResourceName);

/// <summary>
/// The plug-and-play module contract. Savior.Api auto-discovers every
/// <c>Savior.Modules.*.dll</c> beside the executable and instantiates each
/// public parameterless ISaviorModule implementation it finds — no host
/// change needed. To add a module: copy an existing module project, keep its
/// database objects (tables, indexes, views, procedures, functions,
/// triggers, seed data) in its own <c>Scripts/</c> folder as embedded .sql
/// resources, register them here with unique global Order values, and name
/// the assembly Savior.Modules.&lt;Name&gt;. See backend/README.md.
/// </summary>
public interface ISaviorModule
{
    string Name { get; }
    void RegisterServices(IServiceCollection services);
    void MapEndpoints(IEndpointRouteBuilder endpoints);
    IReadOnlyList<ModuleScript> Scripts { get; }
}
