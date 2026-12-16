using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace translate_app.Api.Security;

public sealed class RedisHealthCheck(IDistributedCache cache) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            await cache.GetStringAsync("health:ping", cancellationToken);
            return HealthCheckResult.Healthy();
        }
        catch (Exception)
        {
            // Sem detalhes na resposta: o endpoint é público
            return HealthCheckResult.Unhealthy("Redis unavailable");
        }
    }
}
