using System.Net.Http;
using System.Text;

namespace Savior.Api.Middleware;

/// <summary>
/// Client for the Keycloak (IAM) token endpoint. Requests a DPoP access token
/// via the resource-owner password grant. Keycloak automatically adds the
/// DPoP JWK (`dpop_jwk` claim) to the access token when DPoP is enabled.
/// </summary>
public sealed class KeycloakTokenClient
{
    private readonly HttpClient _httpClient;
    private readonly KeycloakOptions _options;

    public KeycloakTokenClient(HttpClient httpClient, KeycloakOptions options)
    {
        _httpClient = httpClient;
        _options = options;
    }

    public async Task<string> GetAccessTokenAsync(string username, string password, CancellationToken ct = default)
    {
        var tokenUrl = $"{_options.Url.TrimEnd('/')}/protocol/openid-connect/token";

        var form = new Dictionary<string, string>
        {
            ["grant_type"] = "password",
            ["client_id"] = _options.ClientId,
            ["username"] = username,
            ["password"] = password,
            ["scope"] = "openid profile email roles organization"
        };

        // Pushed Authorization Requests (PPID) support (when enabled)
        if (_options.PpidEnabled)
        {
            var nonce = Convert.ToBase64String(new byte[16]);
            var ppos = new
            {
                ppos = new Dictionary<string, string>
                {
                    ["azp"] = _options.ClientId,
                    ["nonce"] = nonce
                }
            };
            form["ppos"] = System.Text.Json.JsonSerializer.Serialize(ppos);
        }

        // DPoP proof support (when enabled)
        if (_options.DPoPEnabled)
        {
            var dpopJwt = DpopProof.Generate(tokenUrl);
            if (!string.IsNullOrEmpty(dpopJwt))
            {
                form["dpop_jwt"] = dpopJwt;
            }
        }

        var content = new FormUrlEncodedContent(form);
        var resp = await _httpClient.PostAsync(tokenUrl, content, ct);
        if (!resp.IsSuccessStatusCode)
        {
            var body = await resp.Content.ReadAsStringAsync(ct);
            throw new InvalidOperationException($"Keycloak token request failed: HTTP {(int)resp.StatusCode} {body}");
        }

        using var doc = System.Text.Json.JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
        var root = doc.RootElement;
        if (!root.TryGetProperty("access_token", out var accessToken) || accessToken.ValueKind == System.Text.Json.JsonValueKind.Null)
            throw new InvalidOperationException("Keycloak token response missing access_token");
        return accessToken.GetString()!;
    }
}
