namespace translate_app.Domain.Services;

public interface IPasswordHasherService
{
    public string Hash(string password);
    public bool Verify(string password, string hashedPassword);

    /// <summary>Gasta o mesmo tempo de um Verify quando o usuário não existe (evita enumeração de e-mails).</summary>
    public void SimulateVerify(string password);
}
