using KeyGate.Core.Repositories;
using Microsoft.EntityFrameworkCore;

namespace KeyGate.Repository;

public class DatabaseProbe(KeyGateDbContext context) : IDatabaseProbe
{
    public Task CheckConnectionAsync(CancellationToken cancellationToken) =>
        context.Database.ExecuteSqlRawAsync("SELECT 1", cancellationToken);
}
