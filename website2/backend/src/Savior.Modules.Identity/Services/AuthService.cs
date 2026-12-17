using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Savior.BuildingBlocks.Auditing;
using Savior.BuildingBlocks.Common;
using Savior.BuildingBlocks.Errors;
using Savior.BuildingBlocks.Security;
using Savior.BuildingBlocks.Tenancy;
using Savior.BuildingBlocks.Validation;
using Savior.Modules.Identity.Data;
using Savior.Modules.Identity.Domain;

namespace Savior.Modules.Identity.Services;

public sealed class LoginRequest
{
    public string Identifier { get; set; } = "";
    public string Username { get; set; } = "";
    public string Email { get; set; } = "";
    public string Password { get; set; } = "";
}

public sealed class RegisterRequest
{
    public string Email { get; set; } = "";
    public string FullName { get; set; } = "";
    public string Department { get; set; } = "";
    public string Password { get; set; } = "";
}

public sealed record IssuedSession(string Token, long ExpiresAtUnix, AppUser User);

public sealed class AuthService
{
    private readonly IUserStore _users;
    private readonly ISessionStore _sessions;
    private readonly IJwtService _jwt;
    private readonly IAuditWriter _audit;
    private readonly SlidingWindowRateLimiter _rateLimiter;
    private readonly LoginLockout _lockout;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        IUserStore users,
        ISessionStore sessions,
        IJwtService jwt,
        IAuditWriter audit,
        SlidingWindowRateLimiter rateLimiter,
        LoginLockout lockout,
        IConfiguration configuration,
        ILogger<AuthService> logger)
    {
        _users = users;
        _sessions = sessions;
        _jwt = jwt;
        _audit = audit;
        _rateLimiter = rateLimiter;
        _lockout = lockout;
        _configuration = configuration;
        _logger = logger;
    }

    private bool EnvAdminConfigured => !string.IsNullOrEmpty(_configuration["SAVIOR_ADMIN_PASSCODE"]);

    private string EnvAdminEmail
    {
        get
        {
            var email = (_configuration["SAVIOR_ADMIN_EMAIL"] ?? "").Trim().ToLowerInvariant();
            return string.IsNullOrEmpty(email) ? "admin@saviorstj.com" : email;
        }
    }

    public async Task<(bool HasAdmin, bool EnvAdminConfigured, int UserCount)> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        var envAdmin = EnvAdminConfigured;
        var hasAdmin = false;
        var adminCount = await _users.CountAdminsAsync(cancellationToken);
        hasAdmin = adminCount > 0 || envAdmin;
        var userCount = await _users.CountUsersAsync(cancellationToken);
        return (hasAdmin, envAdmin, userCount);
    }

    public async Task<IssuedSession> LoginAsync(LoginRequest request, string clientIp, CancellationToken cancellationToken = default)
    {
        if (_rateLimiter.IsRateLimited("login:" + clientIp, 10, TimeSpan.FromMinutes(1)))
        {
            _logger.LogWarning("LOGIN RATE LIMITED {ClientIp}", clientIp);
            throw AppException.TooManyRequests("RATE_LIMITED", "Too many login attempts. Please try again later.");
        }

        var identifier = InputValidation.SanitizeIdentifier(request.Identifier);
        if (identifier.Length == 0)
        {
            identifier = InputValidation.SanitizeIdentifier(request.Email);
            if (identifier.Length == 0) identifier = InputValidation.SanitizeIdentifier(request.Username);
        }
        var password = request.Password;

        if (identifier.Length == 0 || password.Length == 0)
            throw AppException.BadRequest("VALIDATION_ERROR", "username or email and password are required");
        if (identifier.Length > InputValidation.MaxIdentifierLength)
            throw AppException.BadRequest("VALIDATION_ERROR", "identifier too long");

        var (locked, lockedUntil) = _lockout.IsAccountLocked(identifier);
        if (locked)
        {
            _logger.LogWarning("LOGIN ACCOUNT LOCKED {Identifier} {LockedUntil}", identifier, TimeFmt.Rfc3339(lockedUntil));
            throw AppException.Locked("ACCOUNT_LOCKED", "Account temporarily locked due to multiple failed attempts. Please try again later.");
        }

        var envPasscode = _configuration["SAVIOR_ADMIN_PASSCODE"] ?? "";
        var envEmail = EnvAdminEmail;
        if (envPasscode.Length > 0 && identifier == envEmail)
        {
            var passwordBytes = Encoding.UTF8.GetBytes(password);
            var envBytes = Encoding.UTF8.GetBytes(envPasscode);
            if (passwordBytes.Length != envBytes.Length || !CryptographicOperations.FixedTimeEquals(passwordBytes, envBytes))
            {
                RecordFailed(identifier);
                _logger.LogWarning("Failed admin login attempt {Email} {ClientIp}", identifier, clientIp);
                throw AppException.Unauthorized("INVALID_CREDENTIALS", "invalid username/email or password");
            }
            _lockout.ClearFailedAttempts(identifier);

            AppUser adminUser;
            try { adminUser = await _users.UpsertEnvAdminUserAsync(envEmail, password, cancellationToken); }
            catch (AppException) { throw; }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to upsert env admin");
                throw AppException.Internal("INTERNAL_ERROR", "failed to upsert admin");
            }

            var envSession = await IssueSessionAsync(adminUser, cancellationToken);
            _logger.LogInformation("Admin login successful {UserId} {Role} {ClientIp}", adminUser.Id, adminUser.Role, clientIp);
            await _audit.WriteAsync(new AuditEntry
            {
                Action = AuditAction.Login,
                Entity = "users",
                EntityId = adminUser.Id,
                ActorId = adminUser.Id,
                ActorRole = adminUser.Role,
                Ip = clientIp,
                Metadata = new Dictionary<string, object?> { ["method"] = "password", ["adminViaEnv"] = true }
            }, cancellationToken);
            return envSession;
        }

        UserWithHash? user;
        try { user = await _users.FindByIdentifierAsync(identifier, cancellationToken); }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Database error during login");
            throw AppException.Internal("INTERNAL_ERROR", "database error");
        }

        if (user is null || !ScryptKdf.VerifyPassword(password, user.PasswordHash))
        {
            RecordFailed(identifier);
            _logger.LogWarning("Failed login attempt {Identifier} {ClientIp}", identifier, clientIp);
            throw AppException.Unauthorized("INVALID_CREDENTIALS", "invalid username/email or password");
        }

        _lockout.ClearFailedAttempts(identifier);
        var safeUser = user.ToAppUser();
        var session = await IssueSessionAsync(safeUser, cancellationToken);
        _logger.LogInformation("User login successful {UserId} {Role} {ClientIp}", safeUser.Id, safeUser.Role, clientIp);
        await _audit.WriteAsync(new AuditEntry
        {
            Action = AuditAction.Login,
            Entity = "users",
            EntityId = safeUser.Id,
            ActorId = safeUser.Id,
            ActorRole = safeUser.Role,
            Ip = clientIp,
            Metadata = new Dictionary<string, object?> { ["method"] = "password" }
        }, cancellationToken);
        return session;
    }

    public async Task<IssuedSession> RegisterAsync(RegisterRequest request, string clientIp, CancellationToken cancellationToken = default)
    {
        if (_rateLimiter.IsRateLimited("register:" + clientIp, 5, TimeSpan.FromMinutes(1)))
        {
            _logger.LogWarning("REGISTRATION RATE LIMITED {ClientIp}", clientIp);
            throw AppException.TooManyRequests("RATE_LIMITED", "Too many registration attempts. Please try again later.");
        }

        var email = InputValidation.SanitizeIdentifier(request.Email);
        var fullName = (request.FullName ?? "").Trim();
        var department = (request.Department ?? "").Trim();
        var password = request.Password ?? "";

        if (!InputValidation.IsValidEmail(email))
            throw AppException.BadRequest("VALIDATION_ERROR", "valid email required");
        if (fullName.Length == 0 || fullName.Length > 120)
            throw AppException.BadRequest("VALIDATION_ERROR", "full name required (max 120 chars)");
        if (department.Length > 120)
            throw AppException.BadRequest("VALIDATION_ERROR", "department too long");
        var (passwordOk, passwordError) = InputValidation.IsValidPassword(password);
        if (!passwordOk)
            throw AppException.BadRequest("VALIDATION_ERROR", passwordError);

        if (department.Length == 0) department = "Embedded R&D (Okhla HQ)";

        UserWithHash? existing = null;
        try { existing = await _users.FindByIdentifierAsync(email, cancellationToken); }
        catch { /* legacy behavior: lookup errors ignored, create will surface failures */ }
        if (existing is not null)
            throw AppException.Conflict("DUPLICATE_ACCOUNT", "this email is already registered");

        AppUser user;
        try
        {
            user = await _users.CreateUserAsync(email, fullName, department, email, password,
                AppRole.Viewer, UserProfileType.Staff, TenantContext.DefaultTenantId, "", cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create user");
            throw AppException.Internal("INTERNAL_ERROR", "failed to create user");
        }

        var session = await IssueSessionAsync(user, cancellationToken);
        _logger.LogInformation("User registration successful {UserId} {Email} {ClientIp}", user.Id, user.Email, clientIp);
        await _audit.WriteAsync(new AuditEntry
        {
            Action = AuditAction.Create,
            Entity = "users",
            EntityId = user.Id,
            ActorId = user.Id,
            ActorRole = user.Role,
            Ip = clientIp,
            Metadata = new Dictionary<string, object?> { ["email"] = user.Email, ["fullName"] = user.FullName }
        }, cancellationToken);
        return session;
    }

    public async Task<IssuedSession> BootstrapAdminAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        var envAdmin = EnvAdminConfigured;
        var adminCount = await _users.CountAdminsAsync(cancellationToken);
        if (envAdmin || adminCount > 0)
            throw AppException.Forbidden("ADMIN_BOOTSTRAP_LOCKED", "initial tenant admin setup is already locked");

        var email = (request.Email ?? "").Trim().ToLowerInvariant();
        var fullName = (request.FullName ?? "").Trim();
        var department = (request.Department ?? "").Trim();
        var password = request.Password ?? "";

        if (!email.Contains('@') || fullName.Length == 0 || password.Length < 8)
            throw AppException.BadRequest("VALIDATION_ERROR", "valid email, full name, and password (min 8 chars) required");
        if (department.Length == 0) department = "Embedded R&D (Okhla HQ)";

        UserWithHash? existing = null;
        try { existing = await _users.FindByIdentifierAsync(email, cancellationToken); }
        catch { /* ignored, mirrors legacy */ }
        if (existing is not null)
            throw AppException.Conflict("DUPLICATE_ACCOUNT", "an account with this email already exists");

        AppUser user;
        try
        {
            user = await _users.CreateUserAsync(email, fullName, department, email, password,
                AppRole.TenantAdmin, UserProfileType.Staff, TenantContext.DefaultTenantId, "", cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to bootstrap admin");
            throw AppException.Internal("INTERNAL_ERROR", "failed to create user");
        }

        var session = await IssueSessionAsync(user, cancellationToken);
        _logger.LogInformation("TenantAdmin bootstrapped {UserId} {Email}", user.Id, user.Email);
        await _audit.WriteAsync(new AuditEntry
        {
            Action = AuditAction.BootstrapAdmin,
            Entity = "users",
            EntityId = user.Id,
            ActorId = user.Id,
            ActorRole = user.Role,
            Metadata = new Dictionary<string, object?> { ["email"] = user.Email, ["fullName"] = user.FullName }
        }, cancellationToken);
        return session;
    }

    public async Task<(AppUser User, JwtClaims Claims)> GetMeAsync(string token, CancellationToken cancellationToken = default)
    {
        if (token.Length == 0)
            throw AppException.Unauthorized("AUTH_REQUIRED", "valid JWT Bearer authentication required");
        JwtClaims claims;
        try { claims = _jwt.Verify(token); }
        catch (FormatException) { throw AppException.Unauthorized("AUTH_REQUIRED", "invalid or expired token"); }

        var user = await _sessions.GetUserByActiveJtiAsync(claims.Jti, cancellationToken);
        if (user is null)
            throw AppException.Unauthorized("AUTH_REQUIRED", "session not found or revoked");
        return (user, claims);
    }

    public async Task LogoutAsync(string token, CancellationToken cancellationToken = default)
    {
        if (token.Length > 0)
        {
            try
            {
                var claims = _jwt.Verify(token);
                if (claims.Jti.Length > 0)
                {
                    await _sessions.DeleteByJtiAsync(claims.Jti, cancellationToken);
                    _logger.LogInformation("User logout {Jti}", claims.Jti);
                }
            }
            catch (FormatException)
            {
                // Legacy behavior: logout always succeeds, even with an invalid token.
            }
        }
    }

    public async Task<AppUser?> LookupAsync(string email, CancellationToken cancellationToken = default)
    {
        UserWithHash? user;
        try { user = await _users.FindByIdentifierAsync(email, cancellationToken); }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Database error during user lookup");
            throw AppException.Internal("INTERNAL_ERROR", "database error");
        }
        return user?.ToAppUser();
    }

    private void RecordFailed(string identifier)
    {
        if (_lockout.RecordFailedAttempt(identifier))
            _logger.LogWarning("ACCOUNT LOCKED {Identifier}", identifier);
    }

    private async Task<IssuedSession> IssueSessionAsync(AppUser user, CancellationToken cancellationToken)
    {
        var jti = Guid.NewGuid().ToString();
        var expiresAt = DateTimeOffset.UtcNow.AddHours(24).ToUnixTimeSeconds();
        var token = _jwt.Issue(user.Id, user.Username, user.Role, user.ProfileType, user.TenantId, jti, expiresAt);
        try
        {
            await _sessions.RegisterJtiAsync(jti, user.Id, TimeFmt.UnixToRfc3339(expiresAt), cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to register session");
            throw AppException.Internal("INTERNAL_ERROR", "failed to register session");
        }
        return new IssuedSession(token, expiresAt, user);
    }
}
