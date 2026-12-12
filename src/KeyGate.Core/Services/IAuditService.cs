using KeyGate.Core.Dtos;

namespace KeyGate.Core.Services;

public interface IAuditService
{
    /// <summary>Adds the entry to the current unit of work: it is saved with the change it describes, or not at all.</summary>
    Task RecordAsync(string action, string targetType, string? targetId, CancellationToken cancellationToken);

    Task<PagedResult<AuditEntryResponse>> ListEntriesAsync(PageRequest page, CancellationToken cancellationToken);
}
