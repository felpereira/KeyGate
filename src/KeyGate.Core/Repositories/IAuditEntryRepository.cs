using KeyGate.Core.Dtos;
using KeyGate.Core.Entities;

namespace KeyGate.Core.Repositories;

public interface IAuditEntryRepository : IGenericRepository<AuditEntry>
{
    /// <summary>Newest first.</summary>
    Task<PagedResult<AuditEntry>> ListPageAsync(int page, int pageSize, CancellationToken cancellationToken);
}
