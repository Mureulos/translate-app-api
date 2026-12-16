using System.Text;

namespace translate_app.Domain.Abstractions;

/// <summary>
/// Limpeza de texto livre vindo do usuário antes de salvar ou mandar para a IA:
/// normaliza Unicode (NFC), remove caracteres de controle invisíveis (exceto quebra de linha e tab)
/// e apara espaços. A proteção contra XSS fica na saída: a API só devolve JSON e o Angular escapa o HTML.
/// </summary>
public static class InputSanitizer
{
    public static string Clean(string? value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;

        var normalized = value.Normalize(NormalizationForm.FormC);
        var builder = new StringBuilder(normalized.Length);

        foreach (var ch in normalized)
        {
            if (ch is '\n' or '\r' or '\t' || !char.IsControl(ch))
                builder.Append(ch);
        }

        return builder.ToString().Trim();
    }

    public static string NormalizeEmail(string? email) => Clean(email).ToLowerInvariant();
}
