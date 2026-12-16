using translate_app.Domain.Entities;

namespace translate_app.Domain.Services;

/// <summary>Lista de tokens revogados (logout). Guarda o "jti" até o token expirar.</summary>
public interface ITokenRevocationService
{
    Task RevokeAsync(string jti, DateTimeOffset expiresAt, CancellationToken cancellationToken = default);
    Task<bool> IsRevokedAsync(string jti, CancellationToken cancellationToken = default);
}

/// <summary>Bloqueio temporário da conta após várias tentativas de login erradas (força bruta).</summary>
public interface ILoginAttemptService
{
    Task<bool> IsLockedAsync(string email, CancellationToken cancellationToken = default);
    Task RegisterFailureAsync(string email, CancellationToken cancellationToken = default);
    Task ResetAsync(string email, CancellationToken cancellationToken = default);
}

/// <summary>Criptografia simétrica (AES-256-GCM) de campos sensíveis guardados no banco.</summary>
public interface IFieldEncryptionService
{
    string Encrypt(string plainText);
    string Decrypt(string cipherText);
}

/// <summary>Códigos TOTP (Google Authenticator, Microsoft Authenticator, Authy...).</summary>
public interface ITotpService
{
    string GenerateSecret();
    string BuildOtpAuthUri(string secret, string accountName);
    Task<bool> VerifyAsync(int userId, string secret, string code, CancellationToken cancellationToken = default);
}
