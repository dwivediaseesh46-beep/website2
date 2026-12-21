namespace Savior.Api.Security;

/// <summary>
/// Role/portal-based access control helpers over the validated JWT
/// principal claims.
/// </summary>
public static class RbacPolicy
{
    public static bool HasAnyRole(System.Security.Claims.ClaimsPrincipal principal, params string[] roles) =>
        roles.Any(r => principal.HasClaim(c => c.Type == System.Security.Claims.ClaimTypes.Role && c.Value == r));

    public static bool IsPortal(System.Security.Claims.ClaimsPrincipal principal, string portalType) =>
        principal.HasClaim(c => c.Type == "portal_type" && c.Value == portalType);
}
