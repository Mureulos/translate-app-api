using System.ComponentModel.DataAnnotations;

namespace translate_app.Domain.Entities.DTOs
{
    public class AuthDto
    {
        [Required, EmailAddress, StringLength(254)]
        public string Email { get; set; } = string.Empty;

        [Required, StringLength(128)]
        public string Password { get; set; } = string.Empty;

        /// <summary>Código de 6 dígitos do app autenticador (só quando o MFA está ativo).</summary>
        [RegularExpression(@"^\d{6}$", ErrorMessage = "The MFA code must have 6 digits.")]
        public string? MfaCode { get; set; }
    }
}
