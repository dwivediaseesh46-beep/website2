using System.Reflection;
using System.Runtime.Loader;
using Microsoft.Extensions.Logging;
using Savior.BuildingBlocks.Modules;

namespace Savior.Api.Modules;

/// <summary>
/// Plug-and-play module discovery.
///
/// Any assembly named <c>Savior.Modules.*.dll</c> placed next to Savior.Api
/// (or in a <c>Modules</c> subfolder beside it) is loaded into the default
/// AssemblyLoadContext — so module assemblies share Savior.BuildingBlocks
/// types (ISaviorModule, JwtService, ...) with the host — and every public
/// parameterless <see cref="ISaviorModule"/> implementation it contains is
/// instantiated and registered. Dropping the DLL in plugs the module in;
/// removing it (or listing its <see cref="ISaviorModule.Name"/> in
/// Savior:Modules:Disabled / SAVIOR_DISABLED_MODULES) plugs it out.
/// No host code change is required for a module that follows the contract.
/// </summary>
public static class ModuleDiscovery
{
    public static IReadOnlyList<ISaviorModule> Discover(string baseDirectory, ILogger? logger = null)
    {
        var searchDirs = new[] { baseDirectory, Path.Combine(baseDirectory, "Modules") };
        var files = searchDirs
            .Where(Directory.Exists)
            .SelectMany(dir => Directory.GetFiles(dir, "Savior.Modules.*.dll"))
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var modules = new List<ISaviorModule>();
        var seenNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var file in files)
        {
            try
            {
                var assembly = LoadAssembly(file);
                foreach (var type in GetLoadableTypes(assembly))
                {
                    if (type.IsAbstract || type.IsInterface) continue;
                    if (!typeof(ISaviorModule).IsAssignableFrom(type)) continue;
                    if (type.GetConstructor(Type.EmptyTypes) is null) continue;

                    var module = (ISaviorModule)Activator.CreateInstance(type)!;
                    if (!seenNames.Add(module.Name))
                    {
                        logger?.LogWarning("Duplicate module name '{Name}' from {File} ignored", module.Name, file);
                        continue;
                    }
                    modules.Add(module);
                    logger?.LogInformation("Discovered module '{Name}' from {File}", module.Name, Path.GetFileName(file));
                }
            }
            catch (Exception ex)
            {
                logger?.LogWarning(ex, "Skipping module assembly {File} (failed to load)", file);
            }
        }

        return modules
            .OrderBy(m => m.Scripts.Count > 0 ? m.Scripts.Min(s => s.Order) : int.MaxValue)
            .ThenBy(m => m.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static Assembly LoadAssembly(string path)
    {
        var simpleName = Path.GetFileNameWithoutExtension(path);
        var alreadyLoaded = AppDomain.CurrentDomain.GetAssemblies()
            .FirstOrDefault(a => string.Equals(a.GetName().Name, simpleName, StringComparison.OrdinalIgnoreCase));
        return alreadyLoaded ?? AssemblyLoadContext.Default.LoadFromAssemblyPath(path);
    }

    private static IEnumerable<Type> GetLoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            return ex.Types.Where(t => t is not null).Cast<Type>();
        }
    }
}
