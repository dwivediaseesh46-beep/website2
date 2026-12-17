using Npgsql;
using Savior.BuildingBlocks.Common;
using Savior.Infrastructure.Persistence;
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

public sealed class JobPostRepository : IJobPostStore
{
    private const string Columns = """
        id, code, title, department, locations, employment_type, experience, description, responsibilities,
        required_skills, nice_to_have_skills, qualifications, openings, salary_min, salary_max, currency, status,
        application_deadline, published_at, closed_at, COALESCE(posted_by, ''), user_id, tenant_id,
        created_at, updated_at
        """;

    private readonly IDatabaseConnectionFactory _factory;

    public JobPostRepository(IDatabaseConnectionFactory factory) => _factory = factory;

    public async Task<List<JobPost>> ListAsync(string tenantId, bool openOnly, CancellationToken cancellationToken = default)
    {
        var posts = new List<JobPost>();
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = openOnly
            ? $"SELECT {Columns} FROM job_posts WHERE tenant_id = @p1 AND deleted_at IS NULL AND status = 'open' ORDER BY created_at DESC"
            : $"SELECT {Columns} FROM job_posts WHERE tenant_id = @p1 AND deleted_at IS NULL ORDER BY created_at DESC";
        command.Parameters.Add(new NpgsqlParameter("p1", tenantId));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            posts.Add(ReadPost(reader));
        return posts;
    }

    public async Task<JobPost?> GetByIdAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return null;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {Columns} FROM job_posts WHERE id = @p1 AND tenant_id = @p2 AND deleted_at IS NULL";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", tenantId));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadPost(reader) : null;
    }

    public async Task<int> CountAsync(string tenantId, CancellationToken cancellationToken = default)
    {
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM job_posts WHERE tenant_id = @p1";
        command.Parameters.Add(new NpgsqlParameter("p1", tenantId));
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));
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

        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO job_posts (id, code, title, department, locations, employment_type, experience, description, responsibilities,
                required_skills, nice_to_have_skills, qualifications, openings, salary_min, salary_max, currency, status,
                application_deadline, published_at, posted_by, user_id, tenant_id, created_id, updated_id, created_date, updated_date, created_at, updated_at)
            VALUES (@p1,@p2,@p3,@p4,@p5,@p6,@p7,@p8,@p9,@p10,@p11,@p12,@p13,@p14,@p15,@p16,@p17,@p18,@p19,@p20,@p21,@p22,@p23,@p23,@p24,@p24,@p25,@p25)
            """;
        AddPostParameters(command, post, actorId, now, nowText, includeIdCode: true);
        await command.ExecuteNonQueryAsync(cancellationToken);
        return post;
    }

    public async Task<JobPost?> UpdateAsync(JobPost post, string actorId, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var nowText = TimeFmt.Rfc3339(now);
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE job_posts SET title = @p2, department = @p3, locations = @p4, employment_type = @p5, experience = @p6,
                description = @p7, responsibilities = @p8, required_skills = @p9, nice_to_have_skills = @p10, qualifications = @p11,
                openings = @p12, salary_min = @p13, salary_max = @p14, currency = @p15, application_deadline = @p16,
                updated_id = @p17, updated_date = @p18, updated_at = @p19
            WHERE id = @p1 AND tenant_id = @p20 AND deleted_at IS NULL
            """;
        AddPostParameters(command, post, actorId, now, nowText, includeIdCode: false);
        var rows = await command.ExecuteNonQueryAsync(cancellationToken);
        return rows == 0 ? null : await GetByIdAsync(post.Id, post.TenantId, cancellationToken);
    }

    public async Task UpdateStatusAsync(string id, string status, string actorId, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = status == JobPostStatus.Closed
            ? "UPDATE job_posts SET status = @p2, closed_at = @p3, updated_id = @p4, updated_date = @p3, updated_at = @p5 WHERE id = @p1 AND deleted_at IS NULL"
            : "UPDATE job_posts SET status = @p2, closed_at = NULL, published_at = COALESCE(published_at, @p3), updated_id = @p4, updated_date = @p3, updated_at = @p5 WHERE id = @p1 AND deleted_at IS NULL";
        command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(id)));
        command.Parameters.Add(new NpgsqlParameter("p2", status));
        command.Parameters.Add(new NpgsqlParameter("p3", now));
        command.Parameters.Add(new NpgsqlParameter("p4", actorId));
        command.Parameters.Add(new NpgsqlParameter("p5", TimeFmt.Rfc3339(now)));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task SoftDeleteAsync(string id, string actorId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var guid)) return;
        await using var connection = await _factory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "UPDATE job_posts SET deleted_at = now(), updated_id = @p2, updated_date = now(), updated_at = @p3 WHERE id = @p1 AND deleted_at IS NULL";
        command.Parameters.Add(new NpgsqlParameter("p1", guid));
        command.Parameters.Add(new NpgsqlParameter("p2", actorId));
        command.Parameters.Add(new NpgsqlParameter("p3", TimeFmt.NowRfc3339()));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static void AddPostParameters(NpgsqlCommand command, JobPost post, string actorId, DateTimeOffset now, string nowText, bool includeIdCode)
    {
        if (includeIdCode)
        {
            command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(post.Id)));
            command.Parameters.Add(new NpgsqlParameter("p2", post.Code));
        }
        else
        {
            command.Parameters.Add(new NpgsqlParameter("p1", Guid.Parse(post.Id)));
        }

        var i = includeIdCode ? 3 : 2;
        void P(object? value) => command.Parameters.Add(new NpgsqlParameter("p" + i++, value ?? DBNull.Value));

        P(post.Title); P(post.Department); P(post.Locations); P(post.EmploymentType); P(post.Experience);
        P(post.Description); P(post.Responsibilities);
        P(post.RequiredSkills.ToArray()); P(post.NiceToHaveSkills.ToArray());
        P(post.Qualifications); P(post.Openings);
        P(post.SalaryMin.HasValue ? (object)post.SalaryMin.Value : null);
        P(post.SalaryMax.HasValue ? (object)post.SalaryMax.Value : null);
        P(post.Currency);
        if (includeIdCode) P(post.Status);
        P(string.IsNullOrEmpty(post.ApplicationDeadline) ? null : DateTimeOffset.Parse(post.ApplicationDeadline));
        if (includeIdCode)
        {
            P(post.PublishedAt is null ? null : DateTimeOffset.Parse(post.PublishedAt));
            P(post.PostedBy); P(post.UserId); P(post.TenantId); P(actorId); P(now); P(nowText);
        }
        else
        {
            // p17..p20 in UPDATE: actor, updated_date(now), updated_at(text), tenant
            P(actorId); P(now); P(nowText); P(post.TenantId);
        }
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
