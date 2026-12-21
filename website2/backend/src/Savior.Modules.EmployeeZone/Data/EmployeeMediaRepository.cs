using Npgsql;
using Savior.Infrastructure.Persistence;
using Savior.Modules.Common.Data;

namespace Savior.Modules.EmployeeZone.Data;

public sealed class EmployeeMediaItemDto
{
    public string Id { get; set; } = "";
    public string UserId { get; set; } = "";
    public string Title { get; set; } = "";
    public string UploaderName { get; set; } = "";
    public string Department { get; set; } = "";
    public string MediaType { get; set; } = "";
    public string FileName { get; set; } = "";
    public string MimeType { get; set; } = "";
    public long FileSizeBytes { get; set; }
    public string Caption { get; set; } = "";
    public string MediaUrl { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public bool IsSeeded { get; set; }
}

public sealed class EmployeeMediaRepository : GenericRepository
{
    public EmployeeMediaRepository(IDatabaseConnectionFactory factory) : base(factory) { }

    public async Task<List<EmployeeMediaItemDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        var items = new List<EmployeeMediaItemDto>();
        var sql = """
            SELECT id, user_id, title, uploader_name, department, media_type, file_name, mime_type,
                   file_size_bytes, caption, media_url, created_at, is_seeded
            FROM employee_media ORDER BY created_at DESC
            """;
        await using var reader = await ExecuteReaderAsync(sql);
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(new EmployeeMediaItemDto
            {
                Id = reader.GetGuid(0).ToString(),
                UserId = reader.IsDBNull(1) ? "" : reader.GetGuid(1).ToString(),
                Title = reader.GetString(2),
                UploaderName = reader.GetString(3),
                Department = reader.GetString(4),
                MediaType = reader.GetString(5),
                FileName = reader.GetString(6),
                MimeType = reader.GetString(7),
                FileSizeBytes = reader.GetInt64(8),
                Caption = reader.IsDBNull(9) ? "" : reader.GetString(9),
                MediaUrl = reader.GetString(10),
                CreatedAt = reader.GetDateTime(11),
                IsSeeded = reader.GetBoolean(12)
            });
        }
        return items;
    }

    public async Task<EmployeeMediaItemDto?> CreateAsync(
        string? userId, string uploaderName, string title, string department, string mediaType,
        string fileName, string mimeType, long fileSizeBytes, string caption, string mediaUrl,
        CancellationToken cancellationToken = default)
    {
        var userIdParam = Guid.TryParse(userId, out var userGuid) ? userGuid : (object)DBNull.Value;
        var sql = """
            INSERT INTO employee_media (user_id, title, uploader_name, department, media_type,
                file_name, mime_type, file_size_bytes, caption, media_url, created_at)
            VALUES (@p1,@p2,@p3,@p4,@p5,@p6,@p7,@p8,@p9,@p10,@p11)
            RETURNING id, created_at
            """;
        var parameters = new NpgsqlParameter[]
        {
            new("p1", userIdParam),
            new("p2", title),
            new("p3", uploaderName),
            new("p4", department),
            new("p5", mediaType),
            new("p6", fileName),
            new("p7", mimeType),
            new("p8", fileSizeBytes),
            new("p9", caption),
            new("p10", mediaUrl),
            new("p11", DateTime.UtcNow)
        };
        await using var reader = await ExecuteReaderAsync(sql, parameters);
        if (!await reader.ReadAsync(cancellationToken)) return null;
        var id = reader.GetGuid(0).ToString();
        var createdAt = reader.GetDateTime(1);
        return new EmployeeMediaItemDto
        {
            Id = id,
            UserId = userId ?? "",
            Title = title,
            UploaderName = uploaderName,
            Department = department,
            MediaType = mediaType,
            FileName = fileName,
            MimeType = mimeType,
            FileSizeBytes = fileSizeBytes,
            Caption = caption,
            MediaUrl = mediaUrl,
            CreatedAt = createdAt,
            IsSeeded = false
        };
    }

    public async Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid))
            return false;
        var sql = "DELETE FROM employee_media WHERE id = @p1";
        await ExecuteNonQueryAsync(sql, new NpgsqlParameter("p1", guid));
        return true;
    }
}