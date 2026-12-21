using Npgsql;
using Savior.BuildingBlocks.Auditing;
using Savior.BuildingBlocks.Common;
using Savior.BuildingBlocks.Security;
using Savior.Infrastructure.Persistence;
using Savior.Modules.Visitors.Domain;

namespace Savior.Modules.Visitors.Data;

public interface IVisitorPassStore
{
    Task<List<VisitorPassItem>> ListByTenantAsync(string tenantId, bool includeInactive = false, CancellationToken cancellationToken = default);
    Task<VisitorPassItem?> GetByIdAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<VisitorPassItem> CreateAsync(VisitorPassRequest request, string actorId, CancellationToken cancellationToken = default);
    Task<VisitorPassItem> UpdateAsync(string id, VisitorPassRequest request, string actorId, CancellationToken cancellationToken = default);
    Task<VisitorPassItem> ConfirmAsync(string id, VisitorPassRequest request, string actorId, CancellationToken cancellationToken = default);
    Task<VisitorPassItem> ApproveAsync(string id, string actorId, CancellationToken cancellationToken = default);
    Task<VisitorPassItem> RejectAsync(string id, string actorId, CancellationToken cancellationToken = default);
    Task SoftDeleteAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default);
}

public sealed class VisitorPassRepository : IVisitorPassStore
{
    private readonly IDatabaseConnectionFactory _factory;
    private readonly IPiiEncryptionService _piiService;
    private readonly IAuditWriter _audit;

    public VisitorPassRepository(IDatabaseConnectionFactory factory, IPiiEncryptionService piiService, IAuditWriter audit)
    {
        _factory = factory;
        _piiService = piiService;
        _audit = audit;
    }

    public async Task<List<VisitorPassItem>> ListByTenantAsync(string tenantId, bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        var tenant = TenantContext.TenantOrDefault(tenantId);
        var passes = new List<VisitorPassItem>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, visitor_username, encrypted_id_number, encrypted_phone, organization,
                   purpose_of_visit, department_to_visit, preferred_date, requested_time, visit_hours,
                   photo_data_url, notes, status, approved_by, requested_at, approved_at, confirmed_at,
                   full_name, encrypted_email, id_type
            FROM visitor_passes
            WHERE tenant_id = @p1 AND deleted_at IS NULL
            ORDER BY requested_at DESC
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", tenant));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            passes.Add(ReadPass(reader, decrypt: false));
        return passes;
    }

    public async Task<VisitorPassItem> UpdateAsync(string id, VisitorPassRequest request, string actorId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) throw new InvalidOperationException("Invalid ID format");
        var tenantId = TenantContext.TenantOrDefault(request.Organization);
        var now = DateTimeOffset.UtcNow;
        var nowText = DateTimeOffset.UtcNow.ToString("o");

        // Encrypt PII fields if they changed
        var encryptedIdNumber = _piiService.Encrypt(request.IdNumber, "visitor-pii");
        var encryptedPhone = _piiService.Encrypt(request.Phone, "visitor-pii");

        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE visitor_passes SET
                visitor_username = @p3, encrypted_id_number = @p4, encrypted_phone = @p5,
                organization = @p6, purpose_of_visit = @p7, department_to_visit = @p8,
                preferred_date = @p9, requested_time = @p10, visit_hours = @p11,
                photo_data_url = @p12, notes = @p13, status = @p14, approved_by = @p15,
                requested_at = @p16, approved_at = @p17, confirmed_at = @p18,
                tenant_id = @p19, updated_id = @p20, updated_date = @p21, updated_at = @p21
            WHERE id = @p1 AND tenant_id = @p2
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", tenantId));
        command.Parameters.Add(new NpgsqlParameter("p3", request.FullName.Substring(0, Math.Min(20, request.FullName.Length))));
        command.Parameters.Add(new NpgsqlParameter("p4", encryptedIdNumber));
        command.Parameters.Add(new NpgsqlParameter("p5", encryptedPhone));
        command.Parameters.Add(new NpgsqlParameter("p6", request.Organization));
        command.Parameters.Add(new NpgsqlParameter("p7", request.PurposeOfVisit));
        command.Parameters.Add(new NpgsqlParameter("p8", request.DepartmentToVisit));
        command.Parameters.Add(new NpgsqlParameter("p9", request.PreferredDate));
        command.Parameters.Add(new NpgsqlParameter("p10", request.RequestedTime));
        command.Parameters.Add(new NpgsqlParameter("p11", request.VisitHours));
        command.Parameters.Add(new NpgsqlParameter("p12", request.VisitorPhotoDataUrl));
        command.Parameters.Add(new NpgsqlParameter("p13", request.Notes));
        command.Parameters.Add(new NpgsqlParameter("p14", "pending_approval"));
        command.Parameters.Add(new NpgsqlParameter("p15", actorId));
        command.Parameters.Add(new NpgsqlParameter("p16", nowText.ToString()));
        command.Parameters.Add(new NpgsqlParameter("p17", (object?)null)); // approved_at
        command.Parameters.Add(new NpgsqlParameter("p18", (object?)null)); // confirmed_at
        command.Parameters.Add(new NpgsqlParameter("p19", tenantId));
        command.Parameters.Add(new NpgsqlParameter("p20", actorId));
        command.Parameters.Add(new NpgsqlParameter("p21", nowText.ToString()));

        await command.ExecuteNonQueryAsync(cancellationToken);

        var updated = await GetByIdAsync(id, tenantId, cancellationToken) ?? throw new InvalidOperationException("Failed to update visitor pass");

        // Audit
        await _audit.WriteAsync(new AuditEntry
        {
            Action = AuditAction.Update,
            Entity = "visitor_passes",
            EntityId = id,
            ActorId = actorId,
            Metadata = new Dictionary<string, object?> { ["email"] = request.Email }
        }, cancellationToken);

        return updated;
    }

    public async Task<VisitorPassItem?> GetByIdAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        var tenant = TenantContext.TenantOrDefault(tenantId);
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, visitor_username, encrypted_id_number, encrypted_phone, organization,
                   purpose_of_visit, department_to_visit, preferred_date, requested_time, visit_hours,
                   photo_data_url, notes, status, approved_by, requested_at, approved_at, confirmed_at,
                   full_name, encrypted_email, id_type
            FROM visitor_passes
            WHERE id = @p1 AND tenant_id = @p2 AND deleted_at IS NULL
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", tenant));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadPass(reader, decrypt: true) : null;
    }

    public async Task<VisitorPassItem> CreateAsync(VisitorPassRequest request, string actorId, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantContext.TenantOrDefault(request.Organization);
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        var newId = Guid.NewGuid().ToString();

        var encryptedIdNumber = _piiService.Encrypt(request.IdNumber, "visitor-pii");
        var encryptedPhone = _piiService.Encrypt(request.Phone, "visitor-pii");
        var encryptedEmail = _piiService.Encrypt(request.Email, "visitor-pii");
        var encryptedAddress = _piiService.Encrypt(request.VisitorAddress, "visitor-pii");

        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO visitor_passes (
                id, visitor_username, full_name, encrypted_email, encrypted_id_number, encrypted_phone,
                encrypted_address, organization, designation, id_type, vehicle_number,
                department_to_visit, purpose_of_visit, preferred_date, requested_time, visit_hours,
                host_employee, notes, status, approved_by, requested_at, approved_at, confirmed_at,
                photo_data_url, tenant_id, created_id, updated_id, created_date, updated_date, created_at, updated_at
            ) VALUES (
                @id, @username, @fullName, @email, @idNumber, @phone,
                @address, @org, @designation, @idType, @vehicle,
                @dept, @purpose, @date, @time, @hours,
                @host, @notes, @status, @approvedBy, @requestedAt, @approvedAt, @confirmedAt,
                @photoUrl, @tenantId, @createdId, @updatedId, @createdDate, @updatedDate, @createdAt, @updatedAt
            )
            """;
        command.Parameters.Add(new NpgsqlParameter("id", Guid.Parse(newId)));
        command.Parameters.Add(new NpgsqlParameter("username", GenerateUsername(request.FullName)));
        command.Parameters.Add(new NpgsqlParameter("fullName", request.FullName));
        command.Parameters.Add(new NpgsqlParameter("email", encryptedEmail));
        command.Parameters.Add(new NpgsqlParameter("idNumber", encryptedIdNumber));
        command.Parameters.Add(new NpgsqlParameter("phone", encryptedPhone));
        command.Parameters.Add(new NpgsqlParameter("address", encryptedAddress));
        command.Parameters.Add(new NpgsqlParameter("org", request.Organization));
        command.Parameters.Add(new NpgsqlParameter("designation", request.Designation));
        command.Parameters.Add(new NpgsqlParameter("idType", request.IdType));
        command.Parameters.Add(new NpgsqlParameter("vehicle", request.VehicleNumber));
        command.Parameters.Add(new NpgsqlParameter("dept", request.DepartmentToVisit));
        command.Parameters.Add(new NpgsqlParameter("purpose", request.PurposeOfVisit));
        command.Parameters.Add(new NpgsqlParameter("date", request.PreferredDate));
        command.Parameters.Add(new NpgsqlParameter("time", request.RequestedTime));
        command.Parameters.Add(new NpgsqlParameter("hours", request.VisitHours));
        command.Parameters.Add(new NpgsqlParameter("host", request.HostEmployee));
        command.Parameters.Add(new NpgsqlParameter("notes", request.Notes));
        command.Parameters.Add(new NpgsqlParameter("status", "pending_approval"));
        command.Parameters.Add(new NpgsqlParameter("approvedBy", ""));
        command.Parameters.Add(new NpgsqlParameter("requestedAt", nowText));
        command.Parameters.Add(new NpgsqlParameter("approvedAt", (object?)null));
        command.Parameters.Add(new NpgsqlParameter("confirmedAt", (object?)null));
        command.Parameters.Add(new NpgsqlParameter("photoUrl", request.VisitorPhotoDataUrl));
        command.Parameters.Add(new NpgsqlParameter("tenantId", tenantId));
        command.Parameters.Add(new NpgsqlParameter("createdId", actorId));
        command.Parameters.Add(new NpgsqlParameter("updatedId", actorId));
        command.Parameters.Add(new NpgsqlParameter("createdDate", now));
        command.Parameters.Add(new NpgsqlParameter("updatedDate", now));
        command.Parameters.Add(new NpgsqlParameter("createdAt", nowText));
        command.Parameters.Add(new NpgsqlParameter("updatedAt", nowText));
        await command.ExecuteNonQueryAsync(cancellationToken);

        var created = await GetByIdAsync(newId, tenantId, cancellationToken)
            ?? throw new InvalidOperationException("failed to create visitor pass");

        await _audit.WriteAsync(new AuditEntry
        {
            Action = AuditAction.Create,
            Entity = "visitor_passes",
            EntityId = newId,
            ActorId = actorId,
            ActorRole = "visitor",
            Metadata = new Dictionary<string, object?> { ["fullName"] = request.FullName }
        }, cancellationToken);

        return created;
    }

    public async Task<VisitorPassItem> ConfirmAsync(string id, VisitorPassRequest request, string actorId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid))
            throw new InvalidOperationException("invalid id");
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);

        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE visitor_passes SET
                status = 'confirmed', confirmed_at = @p1, photo_data_url = @p2,
                updated_id = @p3, updated_date = @p4, updated_at = @p5
            WHERE id = @p6 AND deleted_at IS NULL
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", nowText));
        command.Parameters.Add(new NpgsqlParameter("p2", request.VisitorPhotoDataUrl));
        command.Parameters.Add(new NpgsqlParameter("p3", actorId));
        command.Parameters.Add(new NpgsqlParameter("p4", now));
        command.Parameters.Add(new NpgsqlParameter("p5", nowText));
        command.Parameters.Add(new NpgsqlParameter("p6", guid));
        await command.ExecuteNonQueryAsync(cancellationToken);

        var tenantId = TenantContext.DefaultTenantId;
        var updated = await GetByIdAsync(id, tenantId, cancellationToken)
            ?? throw new InvalidOperationException("failed to confirm visitor pass");

        await _audit.WriteAsync(new AuditEntry
        {
            Action = AuditAction.Update,
            Entity = "visitor_passes",
            EntityId = id,
            ActorId = actorId,
            Metadata = new Dictionary<string, object?> { ["status"] = "confirmed" }
        }, cancellationToken);

        return updated;
    }

    public async Task<VisitorPassItem> ApproveAsync(string id, string actorId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid))
            throw new InvalidOperationException("invalid id");
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);

        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE visitor_passes SET
                status = 'approved_awaiting_submission', approved_by = @p1, approved_at = @p2,
                updated_id = @p3, updated_date = @p4, updated_at = @p5
            WHERE id = @p6 AND deleted_at IS NULL
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", actorId));
        command.Parameters.Add(new NpgsqlParameter("p2", nowText));
        command.Parameters.Add(new NpgsqlParameter("p3", actorId));
        command.Parameters.Add(new NpgsqlParameter("p4", now));
        command.Parameters.Add(new NpgsqlParameter("p5", nowText));
        command.Parameters.Add(new NpgsqlParameter("p6", guid));
        await command.ExecuteNonQueryAsync(cancellationToken);

        var tenantId = TenantContext.DefaultTenantId;
        var updated = await GetByIdAsync(id, tenantId, cancellationToken)
            ?? throw new InvalidOperationException("failed to approve visitor pass");

        await _audit.WriteAsync(new AuditEntry
        {
            Action = AuditAction.Approve,
            Entity = "visitor_passes",
            EntityId = id,
            ActorId = actorId,
            Metadata = new Dictionary<string, object?> { ["status"] = "approved_awaiting_submission" }
        }, cancellationToken);

        return updated;
    }

    public async Task<VisitorPassItem> RejectAsync(string id, string actorId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid))
            throw new InvalidOperationException("invalid id");
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);

        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE visitor_passes SET
                status = 'rejected', approved_by = @p1, approved_at = @p2,
                updated_id = @p3, updated_date = @p4, updated_at = @p5
            WHERE id = @p6 AND deleted_at IS NULL
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", actorId));
        command.Parameters.Add(new NpgsqlParameter("p2", nowText));
        command.Parameters.Add(new NpgsqlParameter("p3", actorId));
        command.Parameters.Add(new NpgsqlParameter("p4", now));
        command.Parameters.Add(new NpgsqlParameter("p5", nowText));
        command.Parameters.Add(new NpgsqlParameter("p6", guid));
        await command.ExecuteNonQueryAsync(cancellationToken);

        var tenantId = TenantContext.DefaultTenantId;
        var updated = await GetByIdAsync(id, tenantId, cancellationToken)
            ?? throw new InvalidOperationException("failed to reject visitor pass");

        await _audit.WriteAsync(new AuditEntry
        {
            Action = AuditAction.Reject,
            Entity = "visitor_passes",
            EntityId = id,
            ActorId = actorId,
            Metadata = new Dictionary<string, object?> { ["status"] = "rejected" }
        }, cancellationToken);

        return updated;
    }

    public async Task SoftDeleteAsync(string id, string tenantId, string actorId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return;
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);

        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE visitor_passes SET deleted_at = @p1, updated_id = @p2, updated_date = @p3, updated_at = @p4
            WHERE id = @p5 AND tenant_id = @p6 AND deleted_at IS NULL
            """;
        command.Parameters.Add(new NpgsqlParameter("p1", now));
        command.Parameters.Add(new NpgsqlParameter("p2", actorId));
        command.Parameters.Add(new NpgsqlParameter("p3", now));
        command.Parameters.Add(new NpgsqlParameter("p4", nowText));
        command.Parameters.Add(new NpgsqlParameter("p5", guid));
        command.Parameters.Add(new NpgsqlParameter("p6", TenantContext.TenantOrDefault(tenantId)));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private VisitorPassItem ReadPass(NpgsqlDataReader reader, bool decrypt)
    {
        var encryptedIdNumber = reader.GetString(2);
        var encryptedPhone = reader.GetString(3);
        var fullName = reader.GetString(17);
        var encryptedEmail = reader.GetString(18);
        var idType = reader.GetString(19);

        return new VisitorPassItem
        {
            Id = reader.GetGuid(0).ToString(),
            VisitorUsername = reader.GetString(1),
            IdNumber = decrypt ? SafeDecrypt(encryptedIdNumber) : MaskValue(encryptedIdNumber),
            Phone = decrypt ? SafeDecrypt(encryptedPhone) : MaskValue(encryptedPhone),
            FullName = fullName,
            Email = decrypt ? SafeDecrypt(encryptedEmail) : MaskValue(encryptedEmail),
            Organization = reader.GetString(4),
            PurposeOfVisit = reader.GetString(5),
            DepartmentToVisit = reader.GetString(6),
            PreferredDate = reader.GetString(7),
            RequestedTime = reader.GetString(8),
            VisitHours = reader.GetString(9),
            PhotoDataUrl = reader.IsDBNull(10) ? "" : reader.GetString(10),
            Notes = reader.IsDBNull(11) ? "" : reader.GetString(11),
            Status = reader.GetString(12),
            ApprovedBy = reader.IsDBNull(13) ? "" : reader.GetString(13),
            RequestedAt = reader.GetString(14),
            ApprovedAt = reader.IsDBNull(15) ? null : reader.GetString(15),
            ConfirmedAt = reader.IsDBNull(16) ? null : reader.GetString(16),
            IdType = idType,
            Masked = !decrypt
        };
    }

    private string SafeDecrypt(string ciphertext)
    {
        try
        {
            return _piiService.Decrypt(ciphertext, "visitor-pii");
        }
        catch
        {
            return "DECRYPT_FAILED";
        }
    }

    private static string MaskValue(string value)
    {
        if (string.IsNullOrEmpty(value) || value.Length < 4) return "****";
        return value[^4..];
    }

    private static string GenerateUsername(string fullName)
    {
        var slug = new string(fullName.ToLowerInvariant()
            .Where(c => c is >= 'a' and <= 'z' or >= '0' and <= '9').ToArray());
        if (slug.Length > 8) slug = slug[..8];
        if (slug.Length == 0) slug = "visitor";
        return $"vis_{slug}_{Guid.NewGuid().ToString("N")[..6]}";
    }
}
