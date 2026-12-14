using KeyGate.Core.Dtos;
using KeyGate.Core.Entities;
using KeyGate.Core.Repositories;
using Microsoft.EntityFrameworkCore;

namespace KeyGate.Repository.Repositories;

public class AuditEntryRepository(KeyGateDbContext context)
    : GenericRepository<AuditEntry>(context), IAuditEntryRepository
{
    public async Task<PagedResult<AuditEntry>> ListPageAsync(int page, int pageSize, CancellationToken cancellationToken)
    {
        var total = await Entities.CountAsync(cancellationToken);
        var items = await Entities.AsNoTracking()
            .OrderByDescending(entry => entry.OccurredAtUtc)
            .ThenByDescending(entry => entry.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<AuditEntry>(items, page, pageSize, total);
    }
}
