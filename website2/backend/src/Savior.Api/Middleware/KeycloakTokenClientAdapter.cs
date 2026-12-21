using Savior.Modules.Identity.Services;

namespace Savior.Api.Middleware;

public sealed class KeycloakTokenClientAdapter(KeycloakTokenClient inner) : IKeycloakTokenClient
{
    public Task<string> GetAccessTokenAsync(string username, string password, CancellationToken cancellationToken = default) =>
        inner.GetAccessTokenAsync(username, password, cancellationToken);
}
