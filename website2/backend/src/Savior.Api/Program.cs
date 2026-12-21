using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using System.Net.Http;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Savior.Api.Middleware;
using Savior.Api.Security;
using Savior.Api.Services;
using Savior.Api.Modules;
using Savior.BuildingBlocks.Errors;
using Savior.BuildingBlocks.Http;
using Savior.BuildingBlocks.Modules;
using Savior.BuildingBlocks.Security;
using Savior.Infrastructure;
using Savior.Infrastructure.Persistence;
using Savior.Modules.Identity.Data;
using Savior.Modules.Identity.Services;
using Savior.Modules.ApiSalary;
using Savior.Modules.CustomFields;
using Savior.Modules.EmployeeZone;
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
        var database = builder.Configuration["PGDATABASE"] ?? "hrms";
        var sslMode = builder.Configuration["PGSSLMODE"] ?? "disable";
        return $"Host={host};Port={pgPort};Username={user};Password={password};Database={database};SSL Mode={sslMode};Maximum Pool Size=10;Pooling=true";
    }
    return configured ?? "Host=localhost;Port=5432;Username=admin;Password=admin;Database=hrms;SSL Mode=Disable;Maximum Pool Size=10;Pooling=true";
}

string HrmsCertsDir() => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "hrms-certs");

bool MtlsEnabled = File.Exists(Path.Combine(HrmsCertsDir(), "ca.crt"))
    && File.Exists(Path.Combine(HrmsCertsDir(), "ica.crt"))
    && File.Exists(Path.Combine(HrmsCertsDir(), "client.crt"))
    && File.Exists(Path.Combine(HrmsCertsDir(), "client.key"));

KmsConnection? BuildKmsConnection()
{
    if (!MtlsEnabled) return null;
    var loggerFactory = LoggerFactory.Create(logging =>
        logging.AddConsole().SetMinimumLevel(LogLevel.Information));
    var logger = loggerFactory.CreateLogger<KmsConnection>();
    var clientCertPath = Path.Combine(HrmsCertsDir(), "client.crt");
    var clientKeyPath = Path.Combine(HrmsCertsDir(), "client.key");
    var httpClient = KmsHttpClientBuilder.Build(
        "https://localhost:8200",
        Path.Combine(HrmsCertsDir(), "ca.crt"),
        clientCertPath,
        clientKeyPath,
        logger);
    return new KmsConnection(
        httpClient,
        logger,
        "https://localhost:8200",
        "/v1/auth/cert/login",
        "/v1/secret/data/hrms/db",
        "hrms");
}

var jwtSecret = builder.Configuration["SAVIOR_JWT_SECRET"];
if (string.IsNullOrEmpty(jwtSecret))
{
    jwtSecret = ScryptKdf.RandomHex(32);
    builder.Logging.AddFilter("Savior.Api", LogLevel.Warning);
}

// Plug-and-play modules: every Savior.Modules.*.dll beside this executable
// (or in ./Modules) implementing ISaviorModule is auto-discovered â€” drop the
// DLL in to plug a module in, remove it (or disable by name, see below) to
// plug it out. The explicit list is only the fallback when discovery finds
// nothing (e.g. single-file publish), and keeps the project references â€”
// hence the DLL copy-local behavior â€” intact for `dotnet run`.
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
    new RecruitmentModule(),
    new EmployeeZoneModule()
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

// Keycloak token client services
var kcSection = builder.Configuration.GetSection("Keycloak");
var keycloakOptions = new KeycloakOptions(
    kcSection["Url"] ?? "http://localhost:8080/realms/hrms",
    kcSection["Realm"] ?? "hrms",
    kcSection["ClientId"] ?? "hrms",
    bool.TryParse(kcSection["DPoPEnabled"], out var dpop) ? dpop : true,
    bool.TryParse(kcSection["PpidEnabled"], out var ppid) ? ppid : true);
builder.Services.AddSingleton(keycloakOptions);
builder.Services.AddScoped<KeycloakTokenClient>(sp =>
{
    var httpClient = new HttpClient();
    var options = sp.GetRequiredService<KeycloakOptions>();
    return new KeycloakTokenClient(httpClient, options);
});
builder.Services.AddScoped<IKeycloakTokenClient, KeycloakTokenClientAdapter>();

// Resolve connection string — falls back to "hrms" (matching appsettings.json ${PGDATABASE:hrms})
// When mTLS client certs are present in ~/hrms-certs/, OpenBao cert auth will override this.
string connectionString = ResolveConnectionString();
if (MtlsEnabled)
{
    // OpenBao (KMS) mTLS: fetch PostgreSQL credentials via cert auth
    // (POST /v1/auth/cert/login with {"name":"hrms"}) and use them.
    var kms = BuildKmsConnection();
    if (kms == null) throw new InvalidOperationException("KmsConnection could not be built");
    var creds = await kms.GetDatabaseCredentialsAsync();
    connectionString = creds.ToConnectionString();
}
builder.Services.AddSaviorInfrastructure(connectionString);
builder.Services.AddSingleton<IEnumerable<ISaviorModule>>(modules);

// Register PII encryption service (falls back to AES-GCM when OpenBao unavailable)
builder.Services.AddScoped<IPiiEncryptionService>(sp =>
{
    var logger = sp.GetRequiredService<ILogger<PiiEncryptionService>>();
    return new PiiEncryptionService(
        new HttpClient { BaseAddress = new Uri("https://localhost:8200") },
        logger,
        "https://localhost:8200",   // kms.url
        "appdata/visitor/pii",      // pii.path
        "hrms",                     // kms.cert_auth_role
        "visitor/pass",             // pii.transit_prefix
        false);                     // mtlsEnabled
});
foreach (var module in modules)
    module.RegisterServices(builder.Services);

builder.Services.AddSingleton(new MultiRealmJwtValidator());
var app = builder.Build();

app.Logger.LogInformation(
    "Loaded modules: {Modules}",
    string.Join(", ", modules.Select(m => m.Name)));

app.UseMiddleware<ExceptionEnvelopeMiddleware>();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseMiddleware<RequestLoggingMiddleware>();
app.UseMiddleware<CorsMiddleware>();

if (MtlsEnabled)
{
    var caCert = X509Certificate2.CreateFromPemFile(Path.Combine(HrmsCertsDir(), "ca.crt"));
    X509Certificate2? icaCert = File.Exists(Path.Combine(HrmsCertsDir(), "ica.crt"))
        ? X509Certificate2.CreateFromPemFile(Path.Combine(HrmsCertsDir(), "ica.crt"))
        : null;
    app.UseMiddleware<MtlsAuthenticationMiddleware>((RequestDelegate next) => new MtlsAuthenticationMiddleware(
        next,
        NullLogger<MtlsAuthenticationMiddleware>.Instance,
        caCert,
        icaCert,
        clientCertRequired: true,
        vaultEnabled: false,
        vaultUrl: "https://localhost:8200",
        vaultRole: "hrms"));
}

// DPoP + multi-realm JWT validation (Keycloak realms, DPoP proof checks).
// The access token is accepted either as `Authorization: DPoP <access_token>`
// (with a required `DPoP: <proof JWT>` header) or as a standard
// `Authorization: Bearer <access_token>` (no DPoP proof required).
app.UseMiddleware<DpopAuthenticationMiddleware>();

try
{
    using var scope = app.Services.CreateScope();
    var bootstrapper = scope.ServiceProvider.GetRequiredService<DatabaseBootstrapper>();
    await bootstrapper.RunAsync();

    // Seed default admin user (idempotent â€” safe to run on every startup)
  //  var userStore = scope.ServiceProvider.GetRequiredService<IUserStore>();
   // await userStore.UpsertEnvAdminUserAsync("admin1@gmail.com", "password");
    //app.Logger.LogInformation("Seeded default admin user: admin1@gmail.com / password");
}
catch (Exception ex)
{
    app.Logger.LogCritical(ex, "Failed to initialize database schema");
    throw;
}

//if (string.IsNullOrEmpty(builder.Configuration["SAVIOR_JWT_SECRET"]))
  //  app.Logger.LogWarning("SAVIOR_JWT_SECRET not set, using random fallback (JWTs will invalidate on restart)");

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



