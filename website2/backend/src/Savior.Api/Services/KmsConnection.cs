using System.IO;
using System.Net.Http;
using System.Net.Security;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using Savior.BuildingBlocks.Errors;

namespace Savior.Api.Services;

public sealed class DbCredentials
{
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";
    public string Host { get; set; } = "localhost";
    public string Port { get; set; } = "5432";
    public string Database { get; set; } = "hrms";
    public string SslMode { get; set; } = "disable";

    public string ToConnectionString()
    {
        return $"Host={Host};Port={Port};Username={Username};Password={Password};Database={Database};SSL Mode={SslMode};Maximum Pool Size=10;Pooling=true";
    }
}

/// <summary>
/// Central connection to OpenBao (KMS) using mTLS certificate authentication.
/// Handles cert auth login and secret retrieval for database credentials.
/// </summary>
public sealed class KmsConnection
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<KmsConnection> _logger;
    private readonly string _url;
    private readonly string _certAuthLoginPath;
    private readonly string _secretReadPath;
    private readonly string _certAuthRole;
    private string? _token;
    private DateTime _tokenExpiry = DateTime.MinValue;

    public KmsConnection(
        HttpClient httpClient,
        ILogger<KmsConnection> logger,
        string url,
        string certAuthLoginPath,
        string secretReadPath,
        string certAuthRole)
    {
        _httpClient = httpClient;
        _logger = logger;
        _url = url.TrimEnd('/');
        _certAuthLoginPath = certAuthLoginPath;
        _secretReadPath = secretReadPath;
        _certAuthRole = certAuthRole;
    }

    public async Task<DbCredentials> GetDatabaseCredentialsAsync(CancellationToken ct = default)
    {
        await EnsureAuthenticatedAsync(ct);

        var secretUrl = $"{_url}{_secretReadPath}";
        _httpClient.DefaultRequestHeaders.Remove("X-Vault-Token");
        _httpClient.DefaultRequestHeaders.Add("X-Vault-Token", _token!);

        var resp = await _httpClient.GetAsync(secretUrl, ct);
        if (!resp.IsSuccessStatusCode)
        {
            var body = await resp.Content.ReadAsStringAsync(ct);
            _logger.LogError("KMS secret read failed: {StatusCode} {Body}", resp.StatusCode, body);
            throw AppException.Internal("KMS_SECRET_READ_FAILED", $"Failed to read database secret from KMS (HTTP {(int)resp.StatusCode})");
        }

        using var doc = System.Text.Json.JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
        var data = doc.RootElement.GetProperty("data").GetProperty("data");

        var username = data.GetProperty("username").GetString() ?? "";
        var password = data.GetProperty("password").GetString() ?? "";
        var host = data.TryGetProperty("host", out var h) ? h.GetString() ?? "localhost" : "localhost";
        var port = data.TryGetProperty("port", out var p) ? p.GetString() ?? "5432" : "5432";
        var database = data.TryGetProperty("database", out var d) ? d.GetString() ?? "hrms" : "hrms";
        var sslMode = data.TryGetProperty("sslmode", out var s) ? s.GetString() ?? "disable" : "disable";

        _logger.LogInformation("Retrieved database credentials from KMS for user {Username} on {Host}:{Port}/{Database}",
            username, host, port, database);

        return new DbCredentials
        {
            Username = username,
            Password = password,
            Host = host,
            Port = port,
            Database = database,
            SslMode = sslMode
        };
    }

    private async Task EnsureAuthenticatedAsync(CancellationToken ct)
    {
        if (!string.IsNullOrEmpty(_token) && DateTime.UtcNow < _tokenExpiry)
            return;

        var loginUrl = $"{_url}{_certAuthLoginPath}";

        // OpenBao cert auth expects a JSON body with the role name
        var loginPayload = System.Text.Json.JsonSerializer.Serialize(new { name = _certAuthRole });
        var content = new StringContent(loginPayload, Encoding.UTF8, "application/json");

        var resp = await _httpClient.PostAsync(loginUrl, content, ct);
        if (!resp.IsSuccessStatusCode)
        {
            var body = await resp.Content.ReadAsStringAsync(ct);
            _logger.LogError("KMS cert auth failed: {StatusCode} {Body}", resp.StatusCode, body);
            throw AppException.Unauthorized("KMS_AUTH_FAILED", $"KMS certificate authentication failed (HTTP {(int)resp.StatusCode})");
        }

        using var doc = System.Text.Json.JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
        var auth = doc.RootElement.GetProperty("auth");
        _token = auth.GetProperty("client_token").GetString() ?? "";
        var leaseDuration = auth.GetProperty("lease_duration").GetInt64();
        _tokenExpiry = DateTime.UtcNow.AddSeconds(Math.Min(leaseDuration, 3600) - 60);

        _logger.LogInformation("Authenticated to KMS via cert auth, token expires at {Expiry:O}", _tokenExpiry);
    }
}

public static class KmsHttpClientBuilder
{
    public static HttpClient Build(
        string kmsUrl,
        string caCertPath,
        string clientCertPath,
        string clientKeyPath,
        ILogger logger)
    {
        var handler = new HttpClientHandler
        {
            ClientCertificateOptions = ClientCertificateOption.Manual,
            SslProtocols = System.Security.Authentication.SslProtocols.Tls12 | System.Security.Authentication.SslProtocols.Tls13,
            ServerCertificateCustomValidationCallback = (sender, cert, chain, errors) => true
        };

        // --- Client certificate for mTLS ---
        if (!string.IsNullOrEmpty(clientCertPath) && File.Exists(clientCertPath))
        {
            X509Certificate2? clientCert = null;

            if (!string.IsNullOrEmpty(clientKeyPath) && File.Exists(clientKeyPath))
            {
                // Load from PEM cert + key
                var pemCert = X509Certificate2.CreateFromPemFile(clientCertPath, clientKeyPath);

                // Export as PFX so Windows SSPI can access the private key via CNG
                var pfxBytes = pemCert.Export(X509ContentType.Pfx, "");

                // Import into Windows cert store (CurrentUser\My)
                try
                {
                    using var store = new X509Store(StoreName.My, StoreLocation.CurrentUser);
                    store.Open(OpenFlags.ReadWrite);
                    var imported = new X509Certificate2(pfxBytes, "", X509KeyStorageFlags.UserKeySet | X509KeyStorageFlags.PersistKeySet);
                    store.Add(imported);
                    store.Close();

                    // Find by thumbprint in the store
                    using var findStore = new X509Store(StoreName.My, StoreLocation.CurrentUser);
                    findStore.Open(OpenFlags.ReadOnly);
                    var found = findStore.Certificates.Find(X509FindType.FindByThumbprint, pemCert.Thumbprint, false);
                    if (found.Count > 0)
                    {
                        clientCert = found[0];
                        logger.LogInformation("Imported client certificate into CurrentUser cert store and loaded by thumbprint={Thumbprint}", pemCert.Thumbprint);
                    }
                    else
                    {
                        logger.LogWarning("Client certificate imported but not found by thumbprint in store.");
                    }
                    findStore.Close();
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Failed to import client certificate into CurrentUser cert store; mTLS will fail.");
                }
            }
            else
            {
                clientCert = new X509Certificate2(clientCertPath);
            }

            if (clientCert != null && clientCert.PrivateKey != null)
            {
                handler.ClientCertificates.Add(clientCert);
                logger.LogInformation("Using client certificate {ClientCertPath} for KMS mTLS (thumbprint={Thumbprint})",
                    clientCertPath, clientCert.Thumbprint);
            }
            else
            {
                logger.LogWarning("Client certificate {ClientCertPath} has no accessible private key; mTLS may fail.", clientCertPath);
            }
        }

        return new HttpClient(handler) { BaseAddress = new Uri(kmsUrl) };
    }
}
