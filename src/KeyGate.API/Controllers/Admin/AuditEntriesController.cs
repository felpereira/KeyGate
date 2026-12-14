using KeyGate.Core.Dtos;
using KeyGate.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace KeyGate.API.Controllers.Admin;

public class AuditEntriesController(IAuditService audit) : AdminController
{
    [HttpGet("audit-entries")]
    public Task<PagedResult<AuditEntryResponse>> ListEntriesAsync(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default) =>
        audit.ListEntriesAsync(new PageRequest(page, pageSize), cancellationToken);
}
