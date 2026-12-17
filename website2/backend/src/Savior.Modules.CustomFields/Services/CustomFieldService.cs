using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Savior.BuildingBlocks.Auditing;
using Savior.BuildingBlocks.Errors;
using Savior.BuildingBlocks.Http;
using Savior.Modules.CustomFields.Data;
using Savior.Modules.CustomFields.Domain;

namespace Savior.Modules.CustomFields.Services;

public sealed class CreateCustomFieldRequest
{
    public string Label { get; set; } = "";
    public string Key { get; set; } = "";
    public string Type { get; set; } = "text";
    public bool Required { get; set; }
    public List<string> Options { get; set; } = new();
    public string Placeholder { get; set; } = "";
    public int SortOrder { get; set; } = 10;
    public bool IsActive { get; set; } = true;
    public string Target { get; set; } = "";
}

public sealed class UpdateCustomFieldRequest
{
    public string? Label { get; set; }
    public string? Key { get; set; }
    public string? Type { get; set; }
    public bool? Required { get; set; }
    public List<string>? Options { get; set; }
    public string? Placeholder { get; set; }
    public int? SortOrder { get; set; }
    public bool? IsActive { get; set; }
    public string? Target { get; set; }
}

public sealed class UpsertCustomFieldValueRequest
{
    public string FieldKey { get; set; } = "";
    public string EntityType { get; set; } = "";
    public string EntityId { get; set; } = "";
    public string Value { get; set; } = "";
}

public static class CustomFieldTypes
{
    public static readonly string[] SupportedFieldTypes =
    [
        "text", "multiline", "radio", "listbox", "file", "number", "email", "photo", "signature"
    ];
}

public sealed class CustomFieldService
{
    private readonly ICustomFieldStore _store;
    private readonly IAuditWriter _audit;
    private readonly ILogger<CustomFieldService> _logger;

    public CustomFieldService(ICustomFieldStore store, IAuditWriter audit, ILogger<CustomFieldService> logger)
    {
        _store = store;
        _audit = audit;
        _logger = logger;
    }

    public Task<List<CustomFieldDef>> ListDefsAsync(string target, string tenantId, CancellationToken cancellationToken = default) =>
        _store.ListDefsAsync(target, tenantId, cancellationToken);

    public Task<List<CustomFieldDef>> ListAllDefsAsync(string tenantId, CancellationToken cancellationToken = default) =>
        _store.ListAllDefsAsync(tenantId, cancellationToken);

    public Task<CustomFieldDef?> GetDefAsync(string id, string tenantId, CancellationToken cancellationToken = default) =>
        _store.GetDefAsync(id, tenantId, cancellationToken);

    public async Task<CustomFieldDef> CreateAsync(HttpContext ctx, ActorInfo actor, CreateCustomFieldRequest request, CancellationToken cancellationToken = default)
    {
        var label = (request.Label ?? "").Trim();
        var key = (request.Key ?? "").Trim().ToLowerInvariant();
        var type = (request.Type ?? "text").Trim().ToLowerInvariant();
        var target = (request.Target ?? "").Trim();

        if (label.Length == 0 || label.Length > 80)
            throw AppException.BadRequest("VALIDATION_ERROR", "label required (max 80 chars)");
        if (key.Length == 0 || key.Length > 60)
            throw AppException.BadRequest("VALIDATION_ERROR", "key required (max 60 chars)");
        if (!System.Text.RegularExpressions.Regex.IsMatch(key, @"^[a-z][a-z0-9_]*$"))
            throw AppException.BadRequest("VALIDATION_ERROR", "key must start with a letter; lowercase letters, digits, underscore");
        if (!CustomFieldTypes.SupportedFieldTypes.Contains(type))
            throw AppException.BadRequest("VALIDATION_ERROR", $"unsupported field type '{type}'. supported: {string.Join(", ", CustomFieldTypes.SupportedFieldTypes)}");
        if ((type == "radio" || type == "listbox") && (request.Options == null || request.Options.Count < 2))
            throw AppException.BadRequest("VALIDATION_ERROR", $"type '{type}' requires at least 2 options");
        if (target.Length == 0)
            throw AppException.BadRequest("VALIDATION_ERROR", "target form is required");

        var tenantId = ctx.GetTenantId();
        var all = await _store.ListAllDefsAsync(tenantId, cancellationToken);
        if (all.Any(d => d.Key.Equals(key, StringComparison.OrdinalIgnoreCase) && d.Target.Equals(target, StringComparison.OrdinalIgnoreCase)))
            throw AppException.Conflict("DUPLICATE_FIELD", "a field with this key already exists on this form");

        var def = new CustomFieldDef
        {
            Label = label,
            Key = key,
            Type = type,
            Required = request.Required,
            Options = request.Options ?? new(),
            Placeholder = request.Placeholder ?? "",
            SortOrder = request.SortOrder,
            IsActive = request.IsActive,
            Target = target,
            TenantId = tenantId
        };

        try
        {
            var created = await _store.CreateAsync(def, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Create,
                Entity = "custom_field_defs",
                EntityId = created.Id,
                NewValue = new Dictionary<string, object?>
                {
                    ["label"] = created.Label, ["key"] = created.Key, ["type"] = created.Type,
                    ["target"] = created.Target, ["required"] = created.Required, ["isActive"] = created.IsActive
                }
            }, cancellationToken);
            return created;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create custom field");
            throw AppException.Internal("INTERNAL_ERROR", "failed to create custom field");
        }
    }

    public async Task<CustomFieldDef> UpdateAsync(HttpContext ctx, ActorInfo actor, string id, UpdateCustomFieldRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        var existing = await _store.GetDefAsync(id, tenantId, cancellationToken);
        if (existing is null)
            throw AppException.NotFound("FIELD_NOT_FOUND", "custom field not found");

        if (request.Label is not null)
        {
            var label = request.Label.Trim();
            if (label.Length == 0 || label.Length > 80)
                throw AppException.BadRequest("VALIDATION_ERROR", "label required (max 80 chars)");
            existing.Label = label;
        }
        if (request.Key is not null)
        {
            var key = request.Key.Trim().ToLowerInvariant();
            if (!System.Text.RegularExpressions.Regex.IsMatch(key, @"^[a-z][a-z0-9_]*$"))
                throw AppException.BadRequest("VALIDATION_ERROR", "key must start with a letter; lowercase letters, digits, underscore");
            existing.Key = key;
        }
        if (request.Type is not null)
        {
            var type = request.Type.Trim().ToLowerInvariant();
            if (!CustomFieldTypes.SupportedFieldTypes.Contains(type))
                throw AppException.BadRequest("VALIDATION_ERROR", $"unsupported field type '{type}'");
            existing.Type = type;
        }
        if (request.Required is not null) existing.Required = request.Required.Value;
        if (request.Options is not null)
        {
            if ((existing.Type == "radio" || existing.Type == "listbox") && request.Options.Count < 2)
                throw AppException.BadRequest("VALIDATION_ERROR", $"type '{existing.Type}' requires at least 2 options");
            existing.Options = request.Options;
        }
        if (request.Placeholder is not null) existing.Placeholder = request.Placeholder;
        if (request.SortOrder is not null) existing.SortOrder = request.SortOrder.Value;
        if (request.IsActive is not null) existing.IsActive = request.IsActive.Value;
        if (request.Target is not null)
        {
            var target = request.Target.Trim();
            if (target.Length == 0)
                throw AppException.BadRequest("VALIDATION_ERROR", "target form is required");
            existing.Target = target;
        }

        try
        {
            var updated = await _store.UpdateAsync(existing, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Update,
                Entity = "custom_field_defs",
                EntityId = id,
                NewValue = new Dictionary<string, object?>
                {
                    ["label"] = updated.Label, ["key"] = updated.Key, ["type"] = updated.Type,
                    ["target"] = updated.Target, ["required"] = updated.Required, ["isActive"] = updated.IsActive
                }
            }, cancellationToken);
            return updated;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update custom field {Id}", id);
            throw AppException.Internal("INTERNAL_ERROR", "failed to update custom field");
        }
    }

    public async Task DeleteAsync(HttpContext ctx, ActorInfo actor, string id, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        var existing = await _store.GetDefAsync(id, tenantId, cancellationToken);
        if (existing is null)
            throw AppException.NotFound("FIELD_NOT_FOUND", "custom field not found");

        try
        {
            await _store.SoftDeleteAsync(id, tenantId, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Delete,
                Entity = "custom_field_defs",
                EntityId = id,
                OldValue = new Dictionary<string, object?> { ["label"] = existing.Label, ["key"] = existing.Key },
                Metadata = new Dictionary<string, object?> { ["softDelete"] = true }
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to soft delete custom field {Id}", id);
            throw AppException.Internal("INTERNAL_ERROR", "failed to delete custom field");
        }
    }

    public Task<List<CustomFieldValue>> ListValuesAsync(string entityType, string entityId, string tenantId, CancellationToken cancellationToken = default) =>
        _store.ListValuesAsync(entityType, entityId, tenantId, cancellationToken);

    public async Task UpsertValueAsync(HttpContext ctx, ActorInfo actor, UpsertCustomFieldValueRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = ctx.GetTenantId();
        if (string.IsNullOrWhiteSpace(request.FieldKey))
            throw AppException.BadRequest("VALIDATION_ERROR", "fieldKey is required");
        if (string.IsNullOrWhiteSpace(request.EntityType))
            throw AppException.BadRequest("VALIDATION_ERROR", "entityType is required");
        if (string.IsNullOrWhiteSpace(request.EntityId))
            throw AppException.BadRequest("VALIDATION_ERROR", "entityId is required");

        var value = new CustomFieldValue
        {
            FieldKey = request.FieldKey.Trim(),
            EntityType = request.EntityType.Trim(),
            EntityId = request.EntityId.Trim(),
            Value = request.Value ?? "",
            TenantId = tenantId
        };

        try
        {
            await _store.UpsertValueAsync(value, actor.Id, cancellationToken);
            await ctx.AuditFromRequestAsync(_audit, new AuditEntry
            {
                Action = AuditAction.Update,
                Entity = "custom_field_values",
                EntityId = value.EntityId,
                NewValue = new Dictionary<string, object?>
                {
                    ["fieldKey"] = value.FieldKey, ["entityType"] = value.EntityType, ["value"] = value.Value
                }
            }, cancellationToken);
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to upsert custom field value");
            throw AppException.Internal("INTERNAL_ERROR", "failed to save custom field value");
        }
    }
}
