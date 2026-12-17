using Microsoft.AspNetCore.Http;
using Savior.BuildingBlocks.Auditing;
using Savior.BuildingBlocks.Errors;
using Savior.BuildingBlocks.Http;
using Savior.BuildingBlocks.Security;

namespace Savior.BuildingBlocks.Authorization;

public interface ISessionUserResolver
{
    Task<ActorInfo?> ResolveByJtiAsync(string jti, CancellationToken cancellationToken = default);
}

public static class AdminAuthorizer
{
    public static bool IsAdminOrTenantAdmin(string role) =>
        role is "tenantadmin" or "admin" or "approver";

    public static async Task<ActorInfo> AuthorizeAsync(
        HttpContext ctx, IJwtService jwtService, ISessionUserResolver resolver, CancellationToken cancellationToken = default)
    {
        var token = ctx.GetBearerToken();
        if (token.Length == 0)
            throw AppException.Unauthorized("AUTH_REQUIRED", "valid JWT Bearer authentication required");

        JwtClaims claims;
        try { claims = jwtService.Verify(token); }
        catch (FormatException) { throw AppException.Unauthorized("AUTH_REQUIRED", "invalid or expired token"); }

        if (!IsAdminOrTenantAdmin(claims.Role))
            throw AppException.Forbidden("FORBIDDEN_ADMIN", "admin, tenantadmin or approver access required");

        var actor = await resolver.ResolveByJtiAsync(claims.Jti, cancellationToken);
        if (actor is null)
            throw AppException.Unauthorized("AUTH_REQUIRED", "session not found or revoked");

        ctx.SetActor(actor);
        return actor;
    }
}

public static class AnyAuthorizer
{
    public static async Task<ActorInfo> AuthorizeAsync(
        HttpContext ctx, IJwtService jwtService, ISessionUserResolver resolver, CancellationToken cancellationToken = default)
    {
        var token = ctx.GetBearerToken();
        if (token.Length == 0)
            throw AppException.Unauthorized("AUTH_REQUIRED", "valid JWT Bearer authentication required");

        JwtClaims claims;
        try { claims = jwtService.Verify(token); }
        catch (FormatException) { throw AppException.Unauthorized("AUTH_REQUIRED", "invalid or expired token"); }

        var actor = await resolver.ResolveByJtiAsync(claims.Jti, cancellationToken);
        if (actor is null)
            throw AppException.Unauthorized("AUTH_REQUIRED", "session not found or revoked");

        ctx.SetActor(actor);
        return actor;
    }
}
