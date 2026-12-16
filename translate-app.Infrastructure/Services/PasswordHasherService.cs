using translate_app.Domain.Services;

namespace translate_app.Infrastructure.Services
{
    public sealed class PasswordHasherService: IPasswordHasherService
    {
        // Custo 12 (~250 ms por hash): deixa ataque de força bruta offline bem mais caro.
        // Hashes antigos (custo 11) continuam válidos, porque o custo fica gravado no próprio hash.
        private const int WorkFactor = 12;

        // Hash de uma senha qualquer, usado para gastar o mesmo tempo quando o e-mail não existe
        // (evita descobrir quais e-mails estão cadastrados pelo tempo de resposta).
        private static readonly string DummyHash = BCrypt.Net.BCrypt.HashPassword("dummy-password-for-timing", WorkFactor);

        public string Hash(string password) => BCrypt.Net.BCrypt.HashPassword(password, WorkFactor);

        public bool Verify(string password, string hashedPassword)
        {
            if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(hashedPassword))
                return false;

            try
            {
                return BCrypt.Net.BCrypt.Verify(password, hashedPassword);
            }
            catch (BCrypt.Net.SaltParseException)
            {
                return false;
            }
        }

        public void SimulateVerify(string password) => BCrypt.Net.BCrypt.Verify(password ?? string.Empty, DummyHash);
    }
}
