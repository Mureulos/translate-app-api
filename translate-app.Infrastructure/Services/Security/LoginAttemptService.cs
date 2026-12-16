using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;
using translate_app.Domain.Services;

namespace translate_app.Infrastructure.Services.Security;

/// <summary>
/// Depois de N falhas seguidas (padrão 5) a conta fica bloqueada por M minutos (padrão 15).
/// O e-mail é guardado como hash no Redis para não espalhar dado pessoal no cache.
/// </summary>
public sealed class LoginAttemptService(IDistributedCache cache, IConfiguration configuration) : ILoginAttemptService
{
    private int MaxAttempts => configuration.GetValue("Security:MaxFailedLogins", 5);
    private TimeSpan LockoutWindow => TimeSpan.FromMinutes(configuration.GetValue("Security:LockoutMinutes", 15));

    private static string Key(string email)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(email.Trim().ToLowerInvariant()));
        return $"security:login-failures:{Convert.ToHexString(hash)}";
    }

    public async Task<bool> IsLockedAsync(string email, CancellationToken cancellationToken = default)
    {
        var value = await cache.GetStringAsync(Key(email), cancellationToken);
        return int.TryParse(value, out var failures) && failures >= MaxAttempts;
    }

    public async Task RegisterFailureAsync(string email, CancellationToken cancellationToken = default)
    {
        var key = Key(email);
        var value = await cache.GetStringAsync(key, cancellationToken);
        var failures = int.TryParse(value, out var current) ? current + 1 : 1;

        await cache.SetStringAsync(key, failures.ToString(),
            new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = LockoutWindow },
            cancellationToken);
    }

    public Task ResetAsync(string email, CancellationToken cancellationToken = default)
        => cache.RemoveAsync(Key(email), cancellationToken);
}
