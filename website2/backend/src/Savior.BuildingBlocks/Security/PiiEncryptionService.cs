using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Savior.BuildingBlocks.Errors;
using Savior.BuildingBlocks.Security;

namespace Savior.BuildingBlocks.Security;

public interface IPiiEncryptionService
{
    string Encrypt(string plaintext, string keyName = "visitor-pii");
    string Decrypt(string ciphertext, string keyName = "visitor-pii");
}

public sealed class PiiEncryptionService : IPiiEncryptionService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<PiiEncryptionService> _logger;
    private readonly string _openBaoUrl;
    private readonly string _piiPath;
    private readonly string _certAuthRole;
    private readonly string _transitPrefix;
    private string? _token;
    private DateTime _tokenExpiry = DateTime.MinValue;
    private static readonly byte[] _fallbackKey = new byte[32];

    static PiiEncryptionService()
    {
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(_fallbackKey);
    }

    public PiiEncryptionService(
        HttpClient httpClient,
        ILogger<PiiEncryptionService> logger,
        string openBaoUrl,
        string piiPath,
        string certAuthRole,
        string transitPrefix,
        bool mtlsEnabled,
        string? clientCertPath = null,
        string? clientKeyPath = null,
        string? caCertPath = null)
    {
        _httpClient = httpClient;
        _logger = logger;
        _openBaoUrl = openBaoUrl.TrimEnd('/');
        _piiPath = piiPath.TrimStart('/');
        _certAuthRole = certAuthRole;
        _transitPrefix = transitPrefix.TrimEnd('/');

        if (mtlsEnabled && clientCertPath is not null && caCertPath is not null)
        {
            var handler = new HttpClientHandler
            {
                ClientCertificateOptions = ClientCertificateOption.Manual,
                SslProtocols = System.Security.Authentication.SslProtocols.Tls12 | System.Security.Authentication.SslProtocols.Tls13,
                ServerCertificateCustomValidationCallback = (sender, cert, chain, errors) => true
            };

            if (!string.IsNullOrEmpty(clientKeyPath) && File.Exists(clientKeyPath))
            {
                var pemCert = X509Certificate2.CreateFromPemFile(clientCertPath, clientKeyPath);
                var pfxBytes = pemCert.Export(X509ContentType.Pfx, "");
                try
                {
                    using var store = new X509Store(StoreName.My, StoreLocation.CurrentUser);
                    store.Open(OpenFlags.ReadWrite);
                    var imported = new X509Certificate2(pfxBytes, "", X509KeyStorageFlags.UserKeySet | X509KeyStorageFlags.PersistKeySet);
                    store.Add(imported);
                    store.Close();
                    using var findStore = new X509Store(StoreName.My, StoreLocation.CurrentUser);
                    findStore.Open(OpenFlags.ReadOnly);
                    var found = findStore.Certificates.Find(X509FindType.FindByThumbprint, pemCert.Thumbprint, false);
                    if (found.Count > 0)
                        handler.ClientCertificates.Add(found[0]);
                    findStore.Close();
                }
                catch
                {
                    // Fallback handled below
                }
            }

            _httpClient = new HttpClient(handler) { BaseAddress = new Uri(_openBaoUrl) };
        }
        else
        {
            _httpClient.BaseAddress = new Uri(_openBaoUrl);
        }
    }

    public string Encrypt(string plaintext, string keyName = "visitor-pii")
    {
        if (string.IsNullOrEmpty(plaintext)) return plaintext;

        // Try OpenBao Transit first
        try
        {
            var ciphertext = TransitEncryptAsync(keyName, plaintext).GetAwaiter().GetResult();
            return ciphertext;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "OpenBao Transit encrypt failed for key {KeyName}, falling back to AES-GCM", keyName);
            return FallbackEncrypt(plaintext);
        }
    }

    public string Decrypt(string ciphertext, string keyName = "visitor-pii")
    {
        if (string.IsNullOrEmpty(ciphertext)) return ciphertext;

        // Try OpenBao Transit first
        try
        {
            var plaintext = TransitDecryptAsync(keyName, ciphertext).GetAwaiter().GetResult();
            return plaintext;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "OpenBao Transit decrypt failed for key {KeyName}, falling back to AES-GCM", keyName);
            return FallbackDecrypt(ciphertext);
        }
    }

    private async Task<string> TransitEncryptAsync(string keyName, string plaintext)
    {
        await EnsureAuthenticatedAsync();

        var payload = new { plaintext = Convert.ToBase64String(Encoding.UTF8.GetBytes(plaintext)) };
        var json = JsonSerializer.Serialize(payload);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var transitPath = $"{_transitPrefix}/encrypt/{keyName}";
        _httpClient.DefaultRequestHeaders.Remove("X-Vault-Token");
        _httpClient.DefaultRequestHeaders.Add("X-Vault-Token", _token!);

        var resp = await _httpClient.PostAsync(transitPath, content);
        if (!resp.IsSuccessStatusCode)
        {
            var body = await resp.Content.ReadAsStringAsync();
            throw new InvalidOperationException($"OpenBao Transit encrypt failed: HTTP {(int)resp.StatusCode} {body}");
        }

        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
        return doc.RootElement.GetProperty("data").GetProperty("ciphertext").GetString() ?? "";
    }

    private async Task<string> TransitDecryptAsync(string keyName, string ciphertext)
    {
        await EnsureAuthenticatedAsync();

        var payload = new { ciphertext };
        var json = JsonSerializer.Serialize(payload);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var transitPath = $"{_transitPrefix}/decrypt/{keyName}";
        _httpClient.DefaultRequestHeaders.Remove("X-Vault-Token");
        _httpClient.DefaultRequestHeaders.Add("X-Vault-Token", _token!);

        var resp = await _httpClient.PostAsync(transitPath, content);
        if (!resp.IsSuccessStatusCode)
        {
            var body = await resp.Content.ReadAsStringAsync();
            throw new InvalidOperationException($"OpenBao Transit decrypt failed: HTTP {(int)resp.StatusCode} {body}");
        }

        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
        var ciphertextB64 = doc.RootElement.GetProperty("data").GetProperty("plaintext").GetString() ?? "";
        var plaintextBytes = Convert.FromBase64String(ciphertextB64);
        return Encoding.UTF8.GetString(plaintextBytes);
    }

    private async Task EnsureAuthenticatedAsync()
    {
        if (!string.IsNullOrEmpty(_token) && DateTime.UtcNow < _tokenExpiry)
            return;

        var loginUrl = $"{_openBaoUrl}/v1/auth/cert/login";
        var loginPayload = JsonSerializer.Serialize(new { name = _certAuthRole });
        var content = new StringContent(loginPayload, Encoding.UTF8, "application/json");

        var resp = await _httpClient.PostAsync(loginUrl, content);
        if (!resp.IsSuccessStatusCode)
        {
            var body = await resp.Content.ReadAsStringAsync();
            _logger.LogWarning("OpenBao cert auth failed: HTTP {StatusCode} {Body}", resp.StatusCode, body);
            throw new InvalidOperationException("OpenBao cert auth failed");
        }

        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
        var auth = doc.RootElement.GetProperty("auth");
        _token = auth.GetProperty("client_token").GetString() ?? "";
        var leaseDuration = auth.TryGetProperty("lease_duration", out var ld) ? ld.GetInt64() : 3600;
        _tokenExpiry = DateTime.UtcNow.AddSeconds(Math.Min(leaseDuration, 3600) - 60);
    }

    private static string FallbackEncrypt(string plaintext)
    {
        var nonce = new byte[12];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(nonce);
        var plaintextBytes = Encoding.UTF8.GetBytes(plaintext);
        var ciphertext = new byte[plaintextBytes.Length];
        var tag = new byte[16];
        using (var aes = new AesGcm(_fallbackKey, 16))
        {
            aes.Encrypt(nonce, plaintextBytes, ciphertext, tag);
        }
        var result = new byte[1 + nonce.Length + tag.Length + ciphertext.Length];
        result[0] = 1; // version byte: fallback AES-GCM
        Buffer.BlockCopy(nonce, 0, result, 1, nonce.Length);
        Buffer.BlockCopy(tag, 0, result, 1 + nonce.Length, tag.Length);
        Buffer.BlockCopy(ciphertext, 0, result, 1 + nonce.Length + tag.Length, ciphertext.Length);
        return Convert.ToBase64String(result);
    }

    private static string FallbackDecrypt(string ciphertext)
    {
        var result = Convert.FromBase64String(ciphertext);
        if (result.Length == 0 || result[0] != 1)
            throw new InvalidOperationException("Unknown fallback ciphertext format");

        var nonce = new byte[12];
        Buffer.BlockCopy(result, 1, nonce, 0, nonce.Length);
        var tag = new byte[16];
        Buffer.BlockCopy(result, 1 + nonce.Length, tag, 0, tag.Length);
        var ciphertextBytes = new byte[result.Length - 1 - nonce.Length - tag.Length];
        Buffer.BlockCopy(result, 1 + nonce.Length + tag.Length, ciphertextBytes, 0, ciphertextBytes.Length);
        var plaintextBytes = new byte[ciphertextBytes.Length];
        using (var aes = new AesGcm(_fallbackKey, 16))
        {
            aes.Decrypt(nonce, ciphertextBytes, plaintextBytes, tag);
        }
        return Encoding.UTF8.GetString(plaintextBytes);
    }
}
