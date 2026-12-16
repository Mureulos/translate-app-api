using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using translate_app.Domain;
using translate_app.Domain.Services;

namespace translate_app.Infrastructure.Services;

public sealed class UploadFile(IOcrService ocrService, ILogger<UploadFile> logger): IUploadFile
{
    public const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5 MB

    // Assinatura (magic bytes) de cada tipo aceito: a extensão sozinha pode ser falsificada
    private static readonly Dictionary<string, byte[][]> Signatures = new()
    {
        [".png"] = [[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]],
        [".jpg"] = [[0xFF, 0xD8, 0xFF]],
        [".jpeg"] = [[0xFF, 0xD8, 0xFF]],
        [".pdf"] = [[0x25, 0x50, 0x44, 0x46]], // %PDF
        [".txt"] = [],
    };

    private readonly IOcrService _ocrService = ocrService;

    public async Task<FileUploadResult> ExtractFileAsync(IFormFile file)
    {
        var validationResult = await ValidateFileAsync(file);
        if (!validationResult.Success) return validationResult;

        var fullPath = await SaveTempFileAsync(file);

        try
        {
            string extractedText = Path.GetExtension(fullPath) == ".txt"
                ? await File.ReadAllTextAsync(fullPath)
                : await _ocrService.ExtractTextAsync(fullPath);

            return new FileUploadResult
            {
                Success = true,
                ExtractedContent = extractedText
            };
        }
        catch (Exception ex)
        {
            // O detalhe vai só para o log; o cliente recebe uma mensagem genérica
            logger.LogError(ex, "Failed to extract text from uploaded file");
            return new FileUploadResult { Success = false, ErrorMessage = "Could not read the file." };
        }
        finally
        {
            if (File.Exists(fullPath)) File.Delete(fullPath);
        }
    }

    private static async Task<FileUploadResult> ValidateFileAsync(IFormFile? file)
    {
        if (file is null || file.Length == 0)
            return new FileUploadResult { Success = false, ErrorMessage = "File not found!" };

        if (file.Length > MaxFileSizeBytes)
            return new FileUploadResult { Success = false, ErrorMessage = "File is too large (max 5 MB)." };

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!Signatures.TryGetValue(extension, out var signatures))
            return new FileUploadResult { Success = false, ErrorMessage = "Invalid file type." };

        if (signatures.Length == 0)
            return new FileUploadResult { Success = true };

        var header = new byte[8];
        await using var stream = file.OpenReadStream();
        var read = await stream.ReadAsync(header);

        var matches = signatures.Any(sig => read >= sig.Length && header.AsSpan(0, sig.Length).SequenceEqual(sig));
        return matches
            ? new FileUploadResult { Success = true }
            : new FileUploadResult { Success = false, ErrorMessage = "File content does not match its type." };
    }

    private static async Task<string> SaveTempFileAsync(IFormFile file)
    {
        // Nome aleatório: o nome enviado pelo usuário nunca vira caminho no disco (path traversal)
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var fullPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}{extension}");

        await using var stream = new FileStream(fullPath, FileMode.CreateNew);
        await file.CopyToAsync(stream);

        return fullPath;
    }
}
