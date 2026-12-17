using Microsoft.Extensions.Logging;
using Savior.BuildingBlocks.Auditing;
using Savior.BuildingBlocks.Errors;
using Savior.Modules.Settings.Data;

namespace Savior.Modules.Settings.Services;

public sealed class SmtpRequest
{
    public string Host { get; set; } = "";
    public int Port { get; set; }
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";
    public string From { get; set; } = "";
    public bool Secure { get; set; }
}

public sealed class SettingsService
{
    private readonly ISettingsStore _settings;
    private readonly IAuditWriter _audit;
    private readonly ILogger<SettingsService> _logger;

    public SettingsService(ISettingsStore settings, IAuditWriter audit, ILogger<SettingsService> logger)
    {
        _settings = settings;
        _audit = audit;
        _logger = logger;
    }

    public Task<Dictionary<string, string>> GetGeneralSettingsAsync(CancellationToken cancellationToken = default) =>
        _settings.GetSettingMapAsync("", cancellationToken);

    public Task<Dictionary<string, string>> GetSmtpSettingsAsync(CancellationToken cancellationToken = default) =>
        _settings.GetSettingMapAsync("smtp_", cancellationToken);

    public async Task<Dictionary<string, string>> SaveSmtpSettingsAsync(SmtpRequest request, CancellationToken cancellationToken = default)
    {
        var settings = new Dictionary<string, string>
        {
            ["smtp_host"] = request.Host ?? "",
            ["smtp_port"] = request.Port.ToString(),
            ["smtp_username"] = request.Username ?? "",
            ["smtp_password"] = request.Password ?? "",
            ["smtp_from"] = request.From ?? "",
            ["smtp_secure"] = request.Secure ? "true" : "false"
        };

        foreach (var (key, value) in settings)
        {
            try
            {
                await _settings.UpsertAsync(key, value, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to save SMTP setting {Key}", key);
                throw AppException.Internal("INTERNAL_ERROR", "failed to save setting");
            }
        }

        await _audit.WriteAsync(new AuditEntry
        {
            Action = AuditAction.Update,
            Entity = "settings",
            EntityId = "smtp",
            ActorId = "system",
            Metadata = new Dictionary<string, object?>
            {
                ["keys"] = new[] { "smtp_host", "smtp_port", "smtp_username", "smtp_from", "smtp_secure" }
            }
        }, cancellationToken);

        _logger.LogInformation("SMTP settings updated");
        return settings;
    }
}
