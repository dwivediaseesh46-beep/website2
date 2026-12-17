using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Savior.BuildingBlocks.Auditing;
using Savior.BuildingBlocks.Errors;
using Savior.BuildingBlocks.Http;
using Savior.Modules.Leadership.Data;
using Savior.Modules.Leadership.Domain;

namespace Savior.Modules.Leadership.Services;

public sealed class LeadershipRequest
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Title { get; set; } = "";
    public string Category { get; set; } = "";
    public string Message { get; set; } = "";
    public string PhotoUrl { get; set; } = "";
    public string VideoUrl { get; set; } = "";
    public int SortOrder { get; set; }
    public bool IsActive { get; set; }
}

public sealed class LeadershipService
{
    private readonly ILeadershipStore _leadership;
    private readonly IAuditWriter _audit;
    private readonly ILogger<LeadershipService> _logger;

    public LeadershipService(ILeadershipStore leadership, IAuditWriter audit, ILogger<LeadershipService> logger)
    {
        _leadership = leadership;
        _audit = audit;
        _logger = logger;
    }

    public Task<List<LeadershipMember>> ListAsync(CancellationToken cancellationToken = default) =>
        _leadership.ListAsync(cancellationToken);

    public async Task<LeadershipMember> CreateAsync(HttpContext ctx, LeadershipRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(request.Name) || string.IsNullOrEmpty(request.Title))
            throw AppException.BadRequest("VALIDATION_ERROR", "name and title are required");
        if (string.IsNullOrEmpty(request.Category)) request.Category = "executive";

        LeadershipMember member;
        try
        {
            member = await _leadership.UpsertAsync(request.Id ?? "", request.Name, request.Title, request.Category,
                request.Message ?? "", request.PhotoUrl ?? "", request.VideoUrl ?? "", request.SortOrder, request.IsActive, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create leadership member");
            throw AppException.Internal("INTERNAL_ERROR", "failed to create leadership member");
        }

        _logger.LogInformation("Leadership member created {Id}", member.Id);
        await LogPhotoActivityAsync(ctx, request.PhotoUrl ?? "", member.Id, cancellationToken);
        return member;
    }

    public async Task<LeadershipMember> UpdateAsync(HttpContext ctx, string id, LeadershipRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(request.Category)) request.Category = "executive";

        LeadershipMember member;
        try
        {
            member = await _leadership.UpsertAsync(id, request.Name ?? "", request.Title ?? "", request.Category,
                request.Message ?? "", request.PhotoUrl ?? "", request.VideoUrl ?? "", request.SortOrder, request.IsActive, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update leadership member {Id}", id);
            throw AppException.Internal("INTERNAL_ERROR", "failed to update leadership member");
        }

        _logger.LogInformation("Leadership member updated {Id}", id);
        await LogPhotoActivityAsync(ctx, request.PhotoUrl ?? "", member.Id, cancellationToken);
        return member;
    }

    public async Task DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        try
        {
            await _leadership.DeleteAsync(id, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete leadership member {Id}", id);
            throw AppException.Internal("INTERNAL_ERROR", "failed to delete leadership member");
        }
        _logger.LogInformation("Leadership member deleted {Id}", id);
    }

    private async Task LogPhotoActivityAsync(HttpContext ctx, string photoUrl, string memberId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(photoUrl)) return;
        var docName = photoUrl;
        var idx = docName.LastIndexOf('/');
        if (idx >= 0) docName = docName[(idx + 1)..];
        await ctx.LogDocumentActivityAsync(_audit, AuditAction.Upload, docName, "leadership_team", memberId, photoUrl.Length, cancellationToken);
    }
}
