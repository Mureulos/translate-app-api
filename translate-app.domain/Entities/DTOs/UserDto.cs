using System.ComponentModel.DataAnnotations;

namespace translate_app.Domain.Entities.DTOs
{
    /// <summary>Dados de cadastro de um novo usuário.</summary>
    public class UserDto
    {
        [Required, StringLength(100, MinimumLength = 1)]
        public string Name { get; set; } = string.Empty;

        [StringLength(100)]
        public string LastName { get; set; } = string.Empty;

        [Required, EmailAddress, StringLength(254)]
        public string Email { get; set; } = string.Empty;

        [Required, PasswordPolicy]
        public string Password { get; set; } = string.Empty;

        [Range(1, int.MaxValue)]
        public int DefaultLanguage { get; set; }
    }

    /// <summary>Atualização do próprio perfil. Trocar e-mail ou senha exige a senha atual.</summary>
    public class UpdateUserDto
    {
        [Required, StringLength(100, MinimumLength = 1)]
        public string Name { get; set; } = string.Empty;

        [StringLength(100)]
        public string LastName { get; set; } = string.Empty;

        [EmailAddress, StringLength(254)]
        public string? Email { get; set; }

        [Range(1, int.MaxValue)]
        public int DefaultLanguage { get; set; }

        [StringLength(128)]
        public string? CurrentPassword { get; set; }

        [PasswordPolicy]
        public string? NewPassword { get; set; }
    }

    public class MfaCodeDto
    {
        [Required, RegularExpression(@"^\d{6}$", ErrorMessage = "The MFA code must have 6 digits.")]
        public string Code { get; set; } = string.Empty;
    }

    public class DisableMfaDto : MfaCodeDto
    {
        [Required, StringLength(128)]
        public string Password { get; set; } = string.Empty;
    }

    /// <summary>
    /// Senha: 8 a 128 caracteres, com pelo menos uma letra e um número.
    /// O BCrypt só considera os primeiros 72 bytes, por isso o limite superior.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property)]
    public sealed class PasswordPolicyAttribute : ValidationAttribute
    {
        public PasswordPolicyAttribute()
            : base("The password must have 8 to 72 bytes, with at least one letter and one number.") { }

        public override bool IsValid(object? value)
        {
            if (value is null) return true; // [Required] decide se é obrigatória
            if (value is not string password) return false;

            var bytes = System.Text.Encoding.UTF8.GetByteCount(password);
            return password.Length >= 8 && bytes <= 72 &&
                   password.Any(char.IsLetter) && password.Any(char.IsDigit);
        }
    }
}
