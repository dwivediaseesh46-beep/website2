namespace Savior.Modules.Identity.Data;

/// <summary>
/// Loads SQL query scripts from the module's Scripts folder
/// (copied to the output directory at build time).
/// </summary>
public static class SqlScriptLoader
{
    public static string Load(string fileName) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Scripts", $"{fileName}.sql"));
}
