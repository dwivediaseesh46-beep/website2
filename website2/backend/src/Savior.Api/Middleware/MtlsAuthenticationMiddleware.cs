using System.Security.Claims;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.Http;
using Savior.BuildingBlocks.Errors;
using Savior.BuildingBlocks.Http;

namespace Savior.Api.Middleware;

public sealed class MtlsAuthenticationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<MtlsAuthenticationMiddleware> _logger;
    private readonly X509Certificate2 _caCert;
    private readonly X509Certificate2? _intermediateCert;
    private readonly bool _clientCertRequired;
    private readonly bool _vaultEnabled;
    private readonly string _vaultUrl;
    private readonly string _vaultRole;

    public MtlsAuthenticationMiddleware(
        RequestDelegate next,
        ILogger<MtlsAuthenticationMiddleware> logger,
        X509Certificate2 caCert,
        X509Certificate2? intermediateCert,
        bool clientCertRequired,
        bool vaultEnabled,
        string vaultUrl,
        string vaultRole)
    {
        _next = next;
        _logger = logger;
        _caCert = caCert;
        _intermediateCert = intermediateCert;
        _clientCertRequired = clientCertRequired;
        _vaultEnabled = vaultEnabled;
        _vaultUrl = vaultUrl;
        _vaultRole = vaultRole;
    }

    public async Task InvokeAsync(HttpContext ctx)
    {
        var clientCert = ctx.Connection.ClientCertificate;

        if (clientCert == null)
        {
            if (_clientCertRequired)
            {
                _logger.LogWarning("mTLS: Request without client certificate rejected from {Remote}", ctx.Connection.RemoteIpAddress);
                await WriteErrorAsync(ctx, AppException.Unauthorized("MTLS_REQUIRED", "Client certificate is required for mTLS authentication."));
                return;
            }
            await _next(ctx);
            return;
        }

        // Validate client cert chain against the trusted CA
        if (!ValidateClientCert(clientCert, out var validationError))
        {
            _logger.LogWarning("mTLS: Invalid client certificate from {Remote}: {Error}", ctx.Connection.RemoteIpAddress, validationError);
            await WriteErrorAsync(ctx, AppException.Unauthorized("MTLS_INVALID_CERT", $"Client certificate validation failed: {validationError}"));
            return;
        }

        // Optionally verify role via Open Bao / Vault cert auth
        if (_vaultEnabled && !string.IsNullOrEmpty(_vaultUrl))
        {
            var vaultOk = await VerifyCertWithVaultAsync(clientCert, ctx.RequestAborted);
            if (!vaultOk)
            {
                _logger.LogWarning("mTLS: Client certificate rejected by Vault role '{Role}' from {Remote}", _vaultRole, ctx.Connection.RemoteIpAddress);
                await WriteErrorAsync(ctx, AppException.Unauthorized("MTLS_VAULT_REJECTED", $"Client certificate not authorized for role '{_vaultRole}'."));
                return;
            }
        }

        // Build identity from client certificate
        var identity = new ClaimsIdentity("mTLS", ClaimTypes.Name, ClaimTypes.Role);
        identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, clientCert.Thumbprint));
        identity.AddClaim(new Claim(ClaimTypes.Name, ExtractSubjectCn(clientCert)));
        identity.AddClaim(new Claim(ClaimTypes.Role, _vaultRole));
        identity.AddClaim(new Claim("x509:issuer", clientCert.Issuer));
        identity.AddClaim(new Claim("x509:subject", clientCert.Subject));
        identity.AddClaim(new Claim("x509:thumbprint", clientCert.Thumbprint));
        identity.AddClaim(new Claim("x509:notafter", clientCert.NotAfter.ToString("o")));

        ctx.User = new ClaimsPrincipal(identity);
        ctx.SetMtlsCert(clientCert);

        _logger.LogDebug("mTLS: Authenticated client cert {Thumbprint} subject={Subject} role={Role}",
            clientCert.Thumbprint, clientCert.Subject, _vaultRole);

        await _next(ctx);
    }

    private bool ValidateClientCert(X509Certificate2 clientCert, out string error)
    {
        error = "";
        try
        {
            if (clientCert == null)
            {
                error = "Client certificate is null.";
                return false;
            }

            if (DateTimeOffset.UtcNow < clientCert.NotBefore || DateTimeOffset.UtcNow > clientCert.NotAfter)
            {
                error = "Client certificate is expired or not yet valid.";
                return false;
            }

            var chain = new X509Chain
            {
                ChainPolicy =
                {
                    TrustMode = X509ChainTrustMode.CustomRootTrust,
                    RevocationMode = X509RevocationMode.NoCheck,
                    VerificationFlags = X509VerificationFlags.AllowUnknownCertificateAuthority
                }
            };
            chain.ChainPolicy.CustomTrustStore.Add(_caCert);
            if (_intermediateCert != null)
                chain.ChainPolicy.CustomTrustStore.Add(_intermediateCert);

            if (!chain.Build(clientCert))
            {
                error = "Client certificate chain could not be built.";
                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    private static string ExtractSubjectCn(X509Certificate2 cert)
    {
        var subject = cert.Subject;
        foreach (var part in subject.Split(','))
        {
            var trimmed = part.Trim();
            if (trimmed.StartsWith("CN=", StringComparison.OrdinalIgnoreCase))
                return trimmed.Substring(3);
        }
        return subject;
    }

    private async Task<bool> VerifyCertWithVaultAsync(X509Certificate2 clientCert, CancellationToken ct)
    {
        try
        {
            using var httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
            var certPem = Convert.ToBase64String(clientCert.RawData);
            var payload = new
            {
                cert = certPem,
                role = _vaultRole
            };

            var content = new StringContent(
                System.Text.Json.JsonSerializer.Serialize(payload),
                System.Text.UTF8Encoding.UTF8,
                "application/json");

            var resp = await httpClient.PostAsync($"{_vaultUrl.TrimEnd('/')}/v1/auth/cert/login", content, ct);
            if (!resp.IsSuccessStatusCode) return false;

            var doc = System.Text.Json.JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
            var auth = doc.RootElement.GetProperty("auth");
            var policies = auth.GetProperty("policies").EnumerateArray().Select(p => p.GetString() ?? "").ToList();
            return policies.Contains(_vaultRole) || policies.Contains("admin") || policies.Contains("hrms");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "mTLS: Vault role verification failed, denying request.");
            return false;
        }
    }

    private static async Task WriteErrorAsync(HttpContext ctx, AppException error)
    {
        if (ctx.Response.HasStarted) return;
        FapiResult.SetFapiHeaders(ctx);
        ctx.Response.StatusCode = error.StatusCode;
        ctx.Response.ContentType = "application/json";
        var envelope = FapiResult.ErrorEnvelope(ctx, error);
        await ctx.Response.WriteAsync(System.Text.Json.JsonSerializer.Serialize(envelope));
    }
}

public sealed class MtlsOptions
{
    public bool ClientCertRequired { get; }
    public bool VaultEnabled { get; }
    public string VaultUrl { get; }
    public string VaultRole { get; }

    public MtlsOptions(bool clientCertRequired, bool vaultEnabled, string vaultUrl, string vaultRole)
    {
        ClientCertRequired = clientCertRequired;
        VaultEnabled = vaultEnabled;
        VaultUrl = vaultUrl;
        VaultRole = vaultRole;
    }
}

public static class MtlsContextExtensions
{
    private const string MtlsCertKey = "__Savior_MtlsCert__";

    public static void SetMtlsCert(this HttpContext ctx, X509Certificate2 cert) =>
        ctx.Items[MtlsCertKey] = cert;

    public static X509Certificate2? GetMtlsCert(this HttpContext ctx) =>
        ctx.Items.TryGetValue(MtlsCertKey, out var val) ? val as X509Certificate2 : null;
}

public sealed class OpenBaoOptions
{
    public string Url { get; }
    public string CertAuthLoginPath { get; }
    public string SecretReadPath { get; }
    public string CertAuthRole { get; }
    public string CaCertPath { get; }
    public string ClientCertPath { get; }
    public string ClientKeyPath { get; }
    public string InitJsonPath { get; }

    public OpenBaoOptions(string url, string certAuthLoginPath, string secretReadPath, string certAuthRole, string caCertPath, string clientCertPath, string clientKeyPath, string initJsonPath)
    {
        Url = url;
        CertAuthLoginPath = certAuthLoginPath;
        SecretReadPath = secretReadPath;
        CertAuthRole = certAuthRole;
        CaCertPath = caCertPath;
        ClientCertPath = clientCertPath;
        ClientKeyPath = clientKeyPath;
        InitJsonPath = initJsonPath;
    }
}

public sealed class KeycloakOptions
{
    public string Url { get; }
    public string Realm { get; }
    public string ClientId { get; }
    public bool DPoPEnabled { get; }
    public bool PpidEnabled { get; }

    public KeycloakOptions(string url, string realm, string clientId, bool dpopEnabled, bool ppidEnabled)
    {
        Url = url;
        Realm = realm;
        ClientId = clientId;
        DPoPEnabled = dpopEnabled;
        PpidEnabled = ppidEnabled;
    }
}
