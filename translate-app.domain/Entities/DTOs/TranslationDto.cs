using System.ComponentModel.DataAnnotations;

namespace translate_app.Application.UseCases.Translation.Entities.DTOs
{
    public class TranslationDto
    {
        [Required, StringLength(300)]
        public string Text { get; set; } = string.Empty;

        [Range(1, int.MaxValue)]
        public int TargetLanguageId { get; set; }

        [Range(1, int.MaxValue)]
        public int? SourceLanguageId { get; set; }

        [StringLength(100)]
        public string ContextTag { get; set; } = "general";
    }
}
