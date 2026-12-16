using MediatR;
using translate_app.Domain.Abstractions;

namespace translate_app.Application.UseCases.Auth.Logout
{
    /// <param name="Jti">Identificador do token atual (claim "jti").</param>
    /// <param name="ExpiresAt">Quando o token expira (claim "exp").</param>
    public sealed record LogoutCommand(int UserId, string? Jti, DateTimeOffset ExpiresAt) : IRequest<Result<Response>>;
}
