using KeyGate.Core.Repositories;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace KeyGate.API.Health;

public class DatabaseHealthCheck(IDatabaseProbe database) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        // A failure propagates: the framework logs it and reports unhealthy, with no detail in the response.
        await database.CheckConnectionAsync(cancellationToken);
        return HealthCheckResult.Healthy();
    }
}
