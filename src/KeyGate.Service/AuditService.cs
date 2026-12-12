using FluentValidation;
using KeyGate.Core.Dtos;
using KeyGate.Core.Entities;
using KeyGate.Core.Repositories;
using KeyGate.Core.Services;
using KeyGate.Service.Mapping;

namespace KeyGate.Service;

public class AuditService(
    IAuditEntryRepository entries,
    ICurrentActor actor,
    IValidator<PageRequest> pages,
    TimeProvider time) : IAuditService
{
    public Task RecordAsync(
        string action, string targetType, string? targetId, CancellationToken cancellationToken) =>
        entries.AddAsync(
            new AuditEntry
            {
                OccurredAtUtc = time.GetUtcNow().UtcDateTime,
                ActorUserId = actor.UserId,
                Action = action,
                TargetType = targetType,
                TargetId = targetId,
                IpAddress = actor.IpAddress
            },
            cancellationToken);

    public async Task<PagedResult<AuditEntryResponse>> ListEntriesAsync(
        PageRequest page, CancellationToken cancellationToken)
    {
        await pages.ValidateAndThrowAsync(page, cancellationToken);
        var result = await entries.ListPageAsync(page.Page, page.PageSize, cancellationToken);

        return new PagedResult<AuditEntryResponse>(
            [.. result.Items.Select(AuditMapper.MapToResponse)], result.Page, result.PageSize, result.TotalCount);
    }
}
