using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.IdentityModel.Tokens.Jwt;
using translate_app.Domain.Entities;
using translate_app.Domain.Services;

namespace translate_app.Infrastructure.Services
{
    public sealed class TokenService(IConfiguration configuration): ITokenService
    {
        public const int DefaultExpirationInMinutes = 60;

        public string Create(User user, bool mfaVerified = false)
        {
            string stringKey = configuration["Jwt:Key"] ?? throw new InvalidOperationException("JWT Key is not configured.");
            var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(stringKey));
            var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

            var expiration = configuration.GetValue<int?>("Jwt:ExpirationInMinutes") ?? DefaultExpirationInMinutes;
            if (expiration <= 0) expiration = DefaultExpirationInMinutes;

            var claims = new Dictionary<string, object>
            {
                { JwtRegisteredClaimNames.Sub, user.Id.ToString() },
                { JwtRegisteredClaimNames.Email, user.Email },
                // jti identifica o token para permitir revogação no logout
                { JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N") },
                { "role", string.IsNullOrWhiteSpace(user.Role) ? "User" : user.Role },
                { "amr", mfaVerified ? "mfa" : "pwd" },
            };

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Claims = claims,
                IssuedAt = DateTime.UtcNow,
                Expires = DateTime.UtcNow.AddMinutes(expiration),
                SigningCredentials = credentials,
                Issuer = configuration["Jwt:Issuer"],
                Audience = configuration["Jwt:Audience"]
            };

            var handler = new JwtSecurityTokenHandler();
            var securityToken = handler.CreateToken(tokenDescriptor);
            return handler.WriteToken(securityToken);
        }
    }
}
