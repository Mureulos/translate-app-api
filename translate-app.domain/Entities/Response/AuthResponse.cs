namespace translate_app.Domain.Entities.Response
{
    /// <summary>
    /// Quando MfaRequired = true, Token vem vazio: o cliente deve repetir o login enviando MfaCode.
    /// </summary>
    public record AuthResponse(string Token, string Email, string UserName, bool MfaRequired = false);
}
