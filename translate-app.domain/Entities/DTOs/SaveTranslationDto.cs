using System.ComponentModel.DataAnnotations;

namespace translate_app.Domain.Entities.DTOs;

public class SaveTranslationDto
{
    [Required, StringLength(5000)]
    public string Text { get; set; } = string.Empty;

    [Required, StringLength(10000)]
    public string TranslationText { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int? SourceLanguageId { get; set; }

    [Range(1, int.MaxValue)]
    public int TargetLanguageId { get; set; }
}
