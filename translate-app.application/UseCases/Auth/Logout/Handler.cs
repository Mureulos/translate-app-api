using MediatR;
using Microsoft.Extensions.Logging;
using translate_app.Domain.Abstractions;
using translate_app.Domain.Services;

namespace translate_app.Application.UseCases.Auth.Logout
{
    public sealed class Handler(ITokenRevocationService revocation, ILoggerFactory loggerFactory)
        : IRequestHandler<LogoutCommand, Result<Response>>
    {
        private readonly ILogger _securityLog = loggerFactory.CreateLogger("Security");

        public async Task<Result<Response>> Handle(LogoutCommand command, CancellationToken cancellationToken)
        {
            if (!string.IsNullOrEmpty(command.Jti))
                await revocation.RevokeAsync(command.Jti, command.ExpiresAt, cancellationToken);

            _securityLog.LogInformation("Logout: token revoked. UserId={UserId}", command.UserId);
            return Result<Response>.Success(new Response());
        }
    }
}
