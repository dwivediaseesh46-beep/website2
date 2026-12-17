namespace Savior.BuildingBlocks.Validation;

public static class InputValidation
{
    public const int MaxPasswordLength = 128;
    public const int MinPasswordLength = 8;
    public const int MaxIdentifierLength = 254;

    public static bool IsValidEmail(string email)
    {
        if (string.IsNullOrEmpty(email) || email.Length > MaxIdentifierLength) return false;
        var parts = email.Split('@');
        if (parts.Length != 2) return false;
        if (parts[0].Length == 0 || parts[1].Length == 0) return false;
        return parts[1].Contains('.');
    }

    public static (bool Ok, string Error) IsValidPassword(string password)
    {
        if (password.Length < MinPasswordLength) return (false, "password must be at least 8 characters");
        if (password.Length > MaxPasswordLength) return (false, "password too long");
        var hasUpper = false;
        var hasLower = false;
        var hasDigit = false;
        foreach (var ch in password)
        {
            if (ch is >= 'A' and <= 'Z') hasUpper = true;
            else if (ch is >= 'a' and <= 'z') hasLower = true;
            else if (ch is >= '0' and <= '9') hasDigit = true;
        }
        if (!hasUpper || !hasLower || !hasDigit)
            return (false, "password must contain uppercase, lowercase, and a digit");
        return (true, "");
    }

    public static string SanitizeIdentifier(string? input) =>
        (input ?? "").Trim().ToLowerInvariant();

    public static bool ValidRoleCode(string code)
    {
        if (code.Length < 2 || code.Length > 31) return false;
        for (var i = 0; i < code.Length; i++)
        {
            var ch = code[i];
            var isLower = ch is >= 'a' and <= 'z';
            var isDigit = ch is >= '0' and <= '9';
            if (i == 0)
            {
                if (!isLower) return false;
                continue;
            }
            if (!isLower && !isDigit && ch != '_') return false;
        }
        return true;
    }
}
