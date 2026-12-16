using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using translate_app.Domain.Services;

namespace translate_app.Infrastructure.Services.Security;

/// <summary>
/// AES-256-GCM. A chave vem de "Encryption:Key" (variável de ambiente Encryption__Key),
/// qualquer texto longo e aleatório: ele é transformado em 32 bytes com SHA-256.
/// Formato gravado: "v1:" + base64(nonce | tag | cifra).
/// </summary>
public sealed class FieldEncryptionService : IFieldEncryptionService
{
    private const string Prefix = "v1:";
    private const int NonceSize = 12;
    private const int TagSize = 16;
    private readonly byte[] _key;

    public FieldEncryptionService(IConfiguration configuration)
    {
        var secret = configuration["Encryption:Key"];
        if (string.IsNullOrWhiteSpace(secret))
            throw new InvalidOperationException("Encryption:Key is not configured.");
        if (secret.Length < 32)
            throw new InvalidOperationException("Encryption:Key must have at least 32 characters.");

        _key = SHA256.HashData(Encoding.UTF8.GetBytes(secret));
    }

    public string Encrypt(string plainText)
    {
        var plain = Encoding.UTF8.GetBytes(plainText);
        var output = new byte[NonceSize + TagSize + plain.Length];
        var nonce = output.AsSpan(0, NonceSize);
        var tag = output.AsSpan(NonceSize, TagSize);
        var cipher = output.AsSpan(NonceSize + TagSize);

        RandomNumberGenerator.Fill(nonce);
        using var aes = new AesGcm(_key, TagSize);
        aes.Encrypt(nonce, plain, cipher, tag);

        return Prefix + Convert.ToBase64String(output);
    }

    public string Decrypt(string cipherText)
    {
        if (!cipherText.StartsWith(Prefix, StringComparison.Ordinal))
            throw new CryptographicException("Unknown encrypted value format.");

        var data = Convert.FromBase64String(cipherText[Prefix.Length..]);
        if (data.Length < NonceSize + TagSize)
            throw new CryptographicException("Encrypted value is too short.");

        var plain = new byte[data.Length - NonceSize - TagSize];
        using var aes = new AesGcm(_key, TagSize);
        aes.Decrypt(data.AsSpan(0, NonceSize), data.AsSpan(NonceSize + TagSize), data.AsSpan(NonceSize, TagSize), plain);

        return Encoding.UTF8.GetString(plain);
    }
}
