namespace Savior.Modules.Identity.Services;

public interface IKeycloakTokenClient
{
    Task<string> GetAccessTokenAsync(string username, string password, CancellationToken cancellationToken = default);
}
