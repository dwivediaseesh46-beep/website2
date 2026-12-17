using Savior.BuildingBlocks.Validation;
using Savior.Modules.CustomFields.Domain;

namespace Savior.Modules.CustomFields.Services;

public static class CustomFieldValueValidator
{
    public const int MaxTextLength = 2000;
    public const int MaxMultilineLength = 10000;
    public const int MaxFileValueLength = 5_000_000;

    public static List<string> Validate(IReadOnlyList<CustomFieldDef> defs, IReadOnlyDictionary<string, string> values)
    {
        var errors = new List<string>();
        var byKey = new Dictionary<string, CustomFieldDef>(StringComparer.OrdinalIgnoreCase);
        foreach (var def in defs) byKey[def.Key] = def;

        foreach (var key in values.Keys)
        {
            if (!byKey.ContainsKey(key))
                errors.Add($"unknown custom field '{key}'");
        }

        foreach (var def in defs)
        {
            values.TryGetValue(def.Key, out var raw);
            var value = (raw ?? "").Trim();
            if (value.Length == 0)
            {
                if (def.Required) errors.Add($"'{def.Label}' is required");
                continue;
            }

            switch (def.Type)
            {
                case "number":
                    if (!decimal.TryParse(value, System.Globalization.NumberStyles.Number,
                            System.Globalization.CultureInfo.InvariantCulture, out _))
                        errors.Add($"'{def.Label}' must be a number");
                    break;
                case "email":
                    if (!InputValidation.IsValidEmail(value))
                        errors.Add($"'{def.Label}' must be a valid email");
                    break;
                case "radio":
                case "listbox":
                    if (!def.Options.Any(o => string.Equals(o, value, StringComparison.OrdinalIgnoreCase)))
                        errors.Add($"'{def.Label}' must be one of: {string.Join(", ", def.Options)}");
                    break;
                case "multiline":
                    if (value.Length > MaxMultilineLength)
                        errors.Add($"'{def.Label}' is too long (max {MaxMultilineLength} chars)");
                    break;
                case "file":
                case "photo":
                case "signature":
                    if (value.Length > MaxFileValueLength)
                        errors.Add($"'{def.Label}' file is too large");
                    break;
                default:
                    if (value.Length > MaxTextLength)
                        errors.Add($"'{def.Label}' is too long (max {MaxTextLength} chars)");
                    break;
            }
        }
        return errors;
    }
}
