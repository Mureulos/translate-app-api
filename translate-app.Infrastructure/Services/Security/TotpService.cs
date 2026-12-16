using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;
using OtpNet;
using translate_app.Domain.Services;

namespace translate_app.Infrastructure.Services.Security;

public sealed class TotpService(IDistributedCache cache, IConfiguration configuration) : ITotpService
{
    private string Issuer => configuration["Mfa:Issuer"] ?? "Translate App";

    public string GenerateSecret() => Base32Encoding.ToString(KeyGeneration.GenerateRandomKey(20));

    public string BuildOtpAuthUri(string secret, string accountName)
        => new OtpUri(OtpType.Totp, secret, accountName, Issuer).ToString();

    public async Task<bool> VerifyAsync(int userId, string secret, string code, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Length != 6 || !code.All(char.IsDigit))
            return false;

        var totp = new Totp(Base32Encoding.ToBytes(secret));

        // Aceita 1 passo de 30 s antes/depois para tolerar relógio do celular um pouco fora
        if (!totp.VerifyTotp(code, out var timeStep, new VerificationWindow(previous: 1, future: 1)))
            return false;

        // Impede reutilizar o mesmo código (replay) dentro da janela de validade
        var key = $"security:totp-used:{userId}:{timeStep}";
        if (await cache.GetStringAsync(key, cancellationToken) is not null)
            return false;

        await cache.SetStringAsync(key, "1",
            new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(2) },
            cancellationToken);
        return true;
    }
}
