using Microsoft.Extensions.Caching.Distributed;
using translate_app.Domain.Services;

namespace translate_app.Infrastructure.Services.Security;

public sealed class TokenRevocationService(IDistributedCache cache) : ITokenRevocationService
{
    private static string Key(string jti) => $"security:revoked-token:{jti}";

    public async Task RevokeAsync(string jti, DateTimeOffset expiresAt, CancellationToken cancellationToken = default)
    {
        var ttl = expiresAt - DateTimeOffset.UtcNow;
        if (ttl <= TimeSpan.Zero) return; // já expirou, nada a fazer

        await cache.SetStringAsync(Key(jti), "1",
            new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = ttl },
            cancellationToken);
    }

    public async Task<bool> IsRevokedAsync(string jti, CancellationToken cancellationToken = default)
        => await cache.GetStringAsync(Key(jti), cancellationToken) is not null;
}
