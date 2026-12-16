using translate_app.Domain.Abstractions;

namespace translate_app.Application.UseCases.User.Entities.Response
{
    // Sem campo de senha: o hash nunca sai da API
    public class UserResponse: Entity, IAgregateRoot
    {
        public string Name { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public int DefaultLanguage { get; set; }
        public bool MfaEnabled { get; set; }
        public DateTime CreateAt { get; set; } = DateTime.UtcNow;
    }
}
