using Microsoft.AspNetCore.Http;
using Savior.Api.Middleware;
using Savior.Api.Modules;
using Savior.BuildingBlocks.Errors;
using Savior.BuildingBlocks.Http;
using Savior.BuildingBlocks.Modules;
using Savior.BuildingBlocks.Security;
using Savior.Infrastructure;
using Savior.Infrastructure.Persistence;
using Savior.Modules.Identity.Data;
using Savior.Modules.ApiSalary;
using Savior.Modules.CustomFields;
using Savior.Modules.Identity;
using Savior.Modules.Kpi;
using Savior.Modules.Leadership;
using Savior.Modules.Recruitment;
using Savior.Modules.Roles;
using Savior.Modules.Settings;
using Savior.Modules.Users;

var builder = WebApplication.CreateBuilder(args);

var port = builder.Configuration["PORT"] ?? "8089";
builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

string ResolveConnectionString()
{
    var configured = builder.Configuration.GetConnectionString("Postgres");
    var hasPgEnv = new[] { "PGHOST", "PGPORT", "PGUSER", "PGPASSWORD", "PGDATABASE", "PGSSLMODE" }
        .Any(k => !string.IsNullOrEmpty(builder.Configuration[k]));
    if (hasPgEnv)
    {
        var host = builder.Configuration["PGHOST"] ?? "localhost";
        var pgPort = builder.Configuration["PGPORT"] ?? "5432";
        var user = builder.Configuration["PGUSER"] ?? "admin";
        var password = builder.Configuration["PGPASSWORD"] ?? "admin";
        var database = builder.Configuration["PGDATABASE"] ?? "website";
        var sslMode = builder.Configuration["PGSSLMODE"] ?? "disable";
        return $"Host={host};Port={pgPort};Username={user};Password={password};Database={database};SSL Mode={sslMode};Maximum Pool Size=10;Pooling=true";
    }
    return configured ?? "Host=localhost;Port=5432;Username=admin;Password=admin;Database=website;SSL Mode=Disable;Maximum Pool Size=10;Pooling=true";
}

var jwtSecret = builder.Configuration["SAVIOR_JWT_SECRET"];
if (string.IsNullOrEmpty(jwtSecret))
{
    jwtSecret = ScryptKdf.RandomHex(32);
    builder.Logging.AddFilter("Savior.Api", LogLevel.Warning);
}

// Plug-and-play modules: every Savior.Modules.*.dll beside this executable
// (or in ./Modules) implementing ISaviorModule is auto-discovered — drop the
// DLL in to plug a module in, remove it (or disable by name, see below) to
// plug it out. The explicit list is only the fallback when discovery finds
// nothing (e.g. single-file publish), and keeps the project references —
// hence the DLL copy-local behavior — intact for `dotnet run`.
ISaviorModule[] fallbackModules =
[
    new IdentityModule(),
    new RolesModule(),
    new UsersModule(),
    new SettingsModule(),
    new LeadershipModule(),
    new CustomFieldsModule(),
    new KpiModule(),
    new ApiSalaryModule(),
    new RecruitmentModule()
];

using var discoveryLoggerFactory = LoggerFactory.Create(logging =>
    logging.AddConsole().SetMinimumLevel(LogLevel.Information));
var discoveryLogger = discoveryLoggerFactory.CreateLogger("ModuleDiscovery");
var discoveredModules = ModuleDiscovery.Discover(AppContext.BaseDirectory, discoveryLogger);
var businessModules = discoveredModules.Count > 0 ? discoveredModules : fallbackModules;

// Unplug modules by name without recompiling:
//   appsettings  Savior:Modules:Disabled = ["Recruitment", "Kpi"]
//   environment  SAVIOR_DISABLED_MODULES=Recruitment,Kpi
var disabledModules = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
foreach (var entry in builder.Configuration.GetSection("Savior:Modules:Disabled").Get<string[]>() ?? [])
    if (!string.IsNullOrWhiteSpace(entry)) disabledModules.Add(entry.Trim());
foreach (var entry in (builder.Configuration["SAVIOR_DISABLED_MODULES"] ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
    disabledModules.Add(entry);

ISaviorModule[] modules =
[
    new InfrastructureModule(),
    .. businessModules.Where(m => !disabledModules.Contains(m.Name))
];
foreach (var skipped in businessModules.Where(m => disabledModules.Contains(m.Name)))
    discoveryLogger.LogInformation("Module '{Name}' disabled by configuration, not loaded", skipped.Name);

builder.Services.AddSingleton<IJwtService>(new JwtService(jwtSecret));
builder.Services.AddSingleton<SlidingWindowRateLimiter>();
builder.Services.AddSingleton<LoginLockout>();
builder.Services.AddSaviorInfrastructure(ResolveConnectionString());
builder.Services.AddSingleton<IEnumerable<ISaviorModule>>(modules);
foreach (var module in modules)
    module.RegisterServices(builder.Services);

var app = builder.Build();

app.Logger.LogInformation(
    "Loaded modules: {Modules}",
    string.Join(", ", modules.Select(m => m.Name)));

app.UseMiddleware<ExceptionEnvelopeMiddleware>();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseMiddleware<RequestLoggingMiddleware>();
app.UseMiddleware<CorsMiddleware>();

try
{
    using var scope = app.Services.CreateScope();
    var bootstrapper = scope.ServiceProvider.GetRequiredService<DatabaseBootstrapper>();
    await bootstrapper.RunAsync();

    // Seed default admin user (idempotent — safe to run on every startup)
    var userStore = scope.ServiceProvider.GetRequiredService<IUserStore>();
    await userStore.UpsertEnvAdminUserAsync("admin1@gmail.com", "password");
    app.Logger.LogInformation("Seeded default admin user: admin1@gmail.com / password");
}
catch (Exception ex)
{
    app.Logger.LogCritical(ex, "Failed to initialize database schema");
    throw;
}

if (string.IsNullOrEmpty(builder.Configuration["SAVIOR_JWT_SECRET"]))
    app.Logger.LogWarning("SAVIOR_JWT_SECRET not set, using random fallback (JWTs will invalidate on restart)");

foreach (var module in modules)
    module.MapEndpoints(app);

app.MapMethods("/health", ["GET", "POST", "PUT", "PATCH", "DELETE"], (HttpContext ctx) =>
    FapiResult.Ok(ctx, new
    {
        ok = true,
        service = FapiConstants.ServiceName,
        apiVersion = FapiConstants.ApiVersion,
        authScheme = "JWT Bearer (HS256 + JWT JTI Revocation)",
        idFormat = "UUID v4",
        database = "postgres"
    }));

app.MapFallback((HttpContext ctx) =>
{
    throw AppException.NotFound("NOT_FOUND", "route not found");
});

app.Logger.LogInformation(
    "SAVIOR .NET Auth Service starting on port {Port} (service {Service}, version {Version}, database postgres)",
    port, FapiConstants.ServiceName, FapiConstants.ApiVersion);

app.Run();
