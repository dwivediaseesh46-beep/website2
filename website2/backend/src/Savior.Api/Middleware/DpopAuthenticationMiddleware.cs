using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Savior.Api.Security;

namespace Savior.Api.Middleware;

/// <summary>
/// DPoP protected-resource middleware.
///
/// The backend does not require a DPoP access token. The access token is
/// accepted either as `Authorization: DPoP <access_token>` (DPoP bound)
/// or as a standard `Authorization: Bearer <access_token>`; the token is
/// passed through (validated against the Keycloak realm issuers) and the
/// validated identity (portal_type, client_roles, organizations
/// TenantId) is placed on the HttpContext user.
///
/// For DPoP-bound tokens a `DPoP: <proof JWT>` header is required and
/// the proof is validated (typ/alg/jwk, htm, htu, iat, ath hash,
/// signature, cnf.jkt binding).
/// </summary>
public sealed class DpopAuthenticationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly MultiRealmJwtValidator _validator;

    public DpopAuthenticationMiddleware(RequestDelegate next, MultiRealmJwtValidator validator)
    {
        _next = next;
        _validator = validator;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Public auth endpoints (status/login/register/bootstrap-admin,
        // vendor login/register) do not require a DPoP-bound access token.
        var path = context.Request.Path.Value ?? "/";
        if (path.StartsWith("/api/v3/auth/") || path.StartsWith("/api/v3/vendor/"))
        {
            await _next(context).ConfigureAwait(false);
            return;
        }

        // The backend does not require a DPoP access token. Accept the
        // access token either as `Authorization: DPoP <token>` (DPoP
        // bound) or as a standard `Authorization: Bearer <token>`.
        string? accessToken = null;
        var dpopBound = false;
        if (context.Request.Headers.TryGetValue("Authorization", out var authValues) && authValues.Count == 1)
        {
            var header = authValues.ToString();
            if (header.StartsWith("DPoP ", StringComparison.Ordinal))
            {
                accessToken = header.Substring("DPoP ".Length).Trim();
                if (string.IsNullOrEmpty(accessToken))
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    await context.Response.WriteAsync("Unauthorized: missing access token");
                    return;
                }
                dpopBound = true;
            }
            else if (header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                accessToken = header.Substring("Bearer ".Length).Trim();
                if (string.IsNullOrEmpty(accessToken))
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    await context.Response.WriteAsync("Unauthorized: missing access token");
                    return;
                }
            }
        }

        // No access token present: do not reject here; pass the request
        // through without an authenticated identity.
        if (accessToken == null)
        {
            await _next(context).ConfigureAwait(false);
            return;
        }

        string? proofJwt = null;
        if (dpopBound)
        {
            if (!context.Request.Headers.TryGetValue("DPoP", out var proofValues) || proofValues.Count != 1 || string.IsNullOrWhiteSpace(proofValues.ToString()))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsync("Unauthorized: DPoP proof header required");
                return;
            }
            proofJwt = proofValues.ToString();
        }

        var targetUri = $"{context.Request.Scheme}://{context.Request.Host}{context.Request.Path}";
        var method = context.Request.Method;

        try
        {
            var validated = await _validator.ValidateAsync(accessToken).ConfigureAwait(false);
            if (proofJwt != null)
            {
                DpopProofValidator.Validate(accessToken, proofJwt, method, targetUri);
            }

            var identity = new ClaimsIdentity();
            identity.AddClaim(new Claim("portal_type", validated.PortalType));
            foreach (var role in validated.ClientRoles)
                identity.AddClaim(new Claim(ClaimTypes.Role, role));
            if (validated.TenantId != null)
                identity.AddClaim(new Claim("tenant_id", validated.TenantId));

            context.User = new ClaimsPrincipal(identity);
            context.Items["validated_jwt"] = validated;
            if (validated.TenantId != null)
                context.Items["tenant_id"] = validated.TenantId;

            await _next(context).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsync($"Unauthorized: {ex.Message}");
        }
    }
}
