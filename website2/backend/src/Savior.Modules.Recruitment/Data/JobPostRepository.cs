using Npgsql;
using Savior.BuildingBlocks.Common;
using Savior.Infrastructure.Persistence;
using Savior.Modules.Common.Data;
using Savior.Modules.Recruitment.Domain;

namespace Savior.Modules.Recruitment.Data;

public interface IJobPostStore
{
    Task<List<JobPost>> ListAsync(string tenantId, bool openOnly, CancellationToken cancellationToken = default);
    Task<JobPost?> GetByIdAsync(string id, string tenantId, CancellationToken cancellationToken = default);
    Task<int> CountAsync(string tenantId, CancellationToken cancellationToken = default);
    Task<JobPost> CreateAsync(JobPost post, string actorId, string actorName, CancellationToken cancellationToken = default);
    Task<JobPost?> UpdateAsync(JobPost post, string actorId, CancellationToken cancellationToken = default);
    Task UpdateStatusAsync(string id, string status, string actorId, CancellationToken cancellationToken = default);
    Task SoftDeleteAsync(string id, string actorId, CancellationToken cancellationToken = default);
}

public sealed class JobPostRepository : GenericRepository, IJobPostStore
{
    private const string Columns = """
        id, code, title, department, locations, employment_type, experience, description, responsibilities,
        required_skills, nice_to_have_skills, qualifications, openings, salary_min, salary_max, currency, status,
        application_deadline, published_at, closed_at, COALESCE(posted_by, ''), user_id, tenant_id,
        created_at, updated_at
        """;

    public JobPostRepository(IDatabaseConnectionFactory factory) : base(factory) { }

    public async Task<List<JobPost>> ListAsync(string tenantId, bool openOnly, CancellationToken cancellationToken = default)
    {
        var posts = new List<JobPost>();
        var openOnlyWhere = openOnly ? "AND status = 'open'" : "";
        var sql = $"SELECT {Columns} FROM job_posts WHERE tenant_id = @p1 AND deleted_at IS NULL {openOnlyWhere} ORDER BY created_at DESC";
        await using var reader = await ExecuteReaderAsync(sql, new NpgsqlParameter("p1", tenantId));
        while (await reader.ReadAsync(cancellationToken))
            posts.Add(ReadPost(reader));
        return posts;
    }

    public async Task<JobPost?> GetByIdAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        var sql = $"SELECT {Columns} FROM job_posts WHERE id = @p1 AND tenant_id = @p2 AND deleted_at IS NULL";
        await using var reader = await ExecuteReaderAsync(sql, new NpgsqlParameter("p1", guid), new NpgsqlParameter("p2", tenantId));
        return await reader.ReadAsync(cancellationToken) ? ReadPost(reader) : null;
    }

    public async Task<int> CountAsync(string tenantId, CancellationToken cancellationToken = default)
    {
        var sql = "SELECT COUNT(*) FROM job_posts WHERE tenant_id = @p1";
        return await ExecuteScalarAsync<int>(sql, new NpgsqlParameter("p1", tenantId));
    }

    public async Task<JobPost> CreateAsync(JobPost post, string actorId, string actorName, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        post.Id = Guid.NewGuid().ToString();
        post.PostedBy = actorName;
        post.UserId = actorId;
        post.CreatedAt = nowText;
        post.UpdatedAt = nowText;
        if (post.Status == JobPostStatus.Open) post.PublishedAt = nowText;

        var sql = """
            INSERT INTO job_posts (id, code, title, department, locations, employment_type, experience, description, responsibilities,
                required_skills, nice_to_have_skills, qualifications, openings, salary_min, salary_max, currency, status,
                application_deadline, published_at, posted_by, user_id, tenant_id, created_id, updated_id, created_date, updated_date, created_at, updated_at)
            VALUES (@p1,@p2,@p3,@p4,@p5,@p6,@p7,@p8,@p9,@p10,@p11,@p12,@p13,@p14,@p15,@p16,@p17,@p18,@p19,@p20,@p21,@p22,@p23,@p23,@p24,@p24,@p25,@p25)
            """;
        var parameters = new NpgsqlParameter[]
        {
            new("p1", Guid.Parse(post.Id)),
            new("p2", post.Code),
            new("p3", post.Title), new("p4", post.Department), new("p5", post.Locations),
            new("p6", post.EmploymentType), new("p7", post.Experience), new("p8", post.Description),
            new("p9", post.Responsibilities), new("p10", post.RequiredSkills.ToString()),
            new("p11", post.NiceToHaveSkills.ToString()), new("p12", post.Qualifications),
            new("p13", post.Openings), new("p14", post.SalaryMin.HasValue ? (object)post.SalaryMin.Value : DBNull.Value),
            new("p15", post.SalaryMax.HasValue ? (object)post.SalaryMax.Value : DBNull.Value), new("p16", post.Currency),
            new("p17", post.Status), new("p18", (object?)post.ApplicationDeadline ?? DBNull.Value),
            new("p19", (object?)post.PublishedAt ?? DBNull.Value), new("p20", post.PostedBy), new("p21", post.UserId),
            new("p22", post.TenantId), new("p23", now), new("p24", nowText), new("p25", nowText)
        };
        await ExecuteNonQueryAsync(sql, parameters);
        return post;
    }

    public async Task<JobPost?> UpdateAsync(JobPost post, string actorId, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        var sql = """
            UPDATE job_posts SET title = @p2, department = @p3, locations = @p4, employment_type = @p5, experience = @p6,
                description = @p7, responsibilities = @p8, required_skills = @p9, nice_to_have_skills = @p10, qualifications = @p11,
                openings = @p12, salary_min = @p13, salary_max = @p14, currency = @p15, application_deadline = @p16,
                updated_id = @p17, updated_date = @p18, updated_at = @p19
            WHERE id = @p1 AND tenant_id = @p20 AND deleted_at IS NULL
            """;
        var parameters = new NpgsqlParameter[]
        {
            new("p1", Guid.Parse(post.Id)),
            new("p2", post.Title), new("p3", post.Department), new("p4", post.Locations), new("p5", post.EmploymentType),
            new("p6", post.Experience), new("p7", post.Description), new("p8", post.Responsibilities),
            new("p9", post.RequiredSkills.ToString()), new("p10", post.NiceToHaveSkills.ToString()),
            new("p11", post.Qualifications), new("p12", post.Openings),
            new("p13", post.SalaryMin.HasValue ? (object)post.SalaryMin.Value : DBNull.Value),
            new("p14", post.SalaryMax.HasValue ? (object)post.SalaryMax.Value : DBNull.Value), new("p15", post.Currency),
            new("p16", (object?)post.ApplicationDeadline ?? DBNull.Value), new("p17", actorId),
            new("p18", now), new("p19", nowText), new("p20", post.TenantId)
        };
        await ExecuteNonQueryAsync(sql, parameters);
        return await GetByIdAsync(post.Id, post.TenantId, cancellationToken);
    }

    public async Task UpdateStatusAsync(string id, string status, string actorId, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var sql = status == JobPostStatus.Closed
            ? "UPDATE job_posts SET status = @p2, closed_at = @p3, updated_id = @p4, updated_date = @p3, updated_at = @p5 WHERE id = @p1 AND deleted_at IS NULL"
            : "UPDATE job_posts SET status = @p2, closed_at = NULL, published_at = COALESCE(published_at, @p3), updated_id = @p4, updated_date = @p3, updated_at = @p5 WHERE id = @p1 AND deleted_at IS NULL";
        var parameters = new NpgsqlParameter[]
        {
            new("p1", Guid.Parse(id)),
            new("p2", status), new("p3", now), new("p4", actorId), new("p5", TimeFmt.Rfc3339(now))
        };
        await ExecuteNonQueryAsync(sql, parameters);
    }

    public async Task SoftDeleteAsync(string id, string actorId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return;
        var sql = "UPDATE job_posts SET deleted_at = now(), updated_id = @p2, updated_date = now(), updated_at = @p3 WHERE id = @p1 AND deleted_at IS NULL";
        await ExecuteNonQueryAsync(sql, new NpgsqlParameter("p1", guid), new NpgsqlParameter("p2", actorId), new NpgsqlParameter("p3", TimeFmt.NowRfc3339()));
    }

    public static JobPost ReadPost(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0).ToString(),
        Code = reader.GetString(1),
        Title = reader.GetString(2),
        Department = reader.GetString(3),
        Locations = reader.GetString(4),
        EmploymentType = reader.GetString(5),
        Experience = reader.GetString(6),
        Description = reader.GetString(7),
        Responsibilities = reader.GetString(8),
        RequiredSkills = reader.IsDBNull(9) ? new List<string>() : reader.GetFieldValue<string[]>(9).ToList(),
        NiceToHaveSkills = reader.IsDBNull(10) ? new List<string>() : reader.GetFieldValue<string[]>(10).ToList(),
        Qualifications = reader.GetString(11),
        Openings = reader.GetInt32(12),
        SalaryMin = reader.IsDBNull(13) ? null : reader.GetDecimal(13),
        SalaryMax = reader.IsDBNull(14) ? null : reader.GetDecimal(14),
        Currency = reader.GetString(15),
        Status = reader.GetString(16),
        ApplicationDeadline = reader.IsDBNull(17) ? null : reader.GetFieldValue<DateTimeOffset>(17).ToString("yyyy-MM-dd"),
        PublishedAt = reader.IsDBNull(18) ? null : TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(18)),
        ClosedAt = reader.IsDBNull(19) ? null : TimeFmt.Rfc3339(reader.GetFieldValue<DateTimeOffset>(19)),
        PostedBy = reader.GetString(20),
        UserId = reader.IsDBNull(21) ? null : reader.GetString(21),
        TenantId = reader.GetString(22),
        CreatedAt = reader.GetString(23),
        UpdatedAt = reader.GetString(24)
    };
}