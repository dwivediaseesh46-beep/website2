using System.Text;

namespace Savior.Modules.Identity.Services;

public static class KeycloakIdentity
{
    public static (string? Username, List<string> Roles) Parse(string accessToken)
    {
        var parts = accessToken.Split('.');
        if (parts.Length < 2)
        {
            return (null, new List<string>());
        }

        var payload = parts[1].Replace('-', '+').Replace('_', '/');
        var padding = (4 - payload.Length % 4) % 4;
        payload += new string('=', padding);

        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(payload);
        }
        catch (FormatException)
        {
            return (null, new List<string>());
        }

        string json;
        try
        {
            json = Encoding.UTF8.GetString(bytes);
        }
        catch (ArgumentException)
        {
            return (null, new List<string>());
        }

        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(json);
            var root = doc.RootElement;

            string? username = null;
            if (root.TryGetProperty("preferred_username", out var preferred) && preferred.ValueKind == System.Text.Json.JsonValueKind.String)
            {
                username = preferred.GetString();
            }
            if (username is null && root.TryGetProperty("email", out var email) && email.ValueKind == System.Text.Json.JsonValueKind.String)
            {
                username = email.GetString();
            }

            var roles = new List<string>();
            if (root.TryGetProperty("realm_access", out var realmAccess) &&
                realmAccess.TryGetProperty("roles", out var rolesArray) &&
                rolesArray.ValueKind == System.Text.Json.JsonValueKind.Array)
            {
                foreach (var item in rolesArray.EnumerateArray())
                {
                    if (item.ValueKind == System.Text.Json.JsonValueKind.String)
                    {
                        roles.Add(item.GetString()!);
                    }
                }
            }

            return (username, roles);
        }
        catch (System.Text.Json.JsonException)
        {
            return (null, new List<string>());
        }
    }
}
