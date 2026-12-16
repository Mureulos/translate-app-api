using MediatR;
using Microsoft.Extensions.Logging;
using translate_app.Domain.Abstractions;
using translate_app.Domain.Entities.Response;
using translate_app.Domain.Repositories;
using translate_app.Domain.Services;

namespace translate_app.Application.UseCases.Auth.Login
{
    public sealed class Handler : IRequestHandler<LoginCommand, Result<AuthResponse>>
    {
        private readonly IUserRepository _userRepository;
        private readonly ITokenService _tokenService;
        private readonly IPasswordHasherService _passwordHasher;
        private readonly ILoginAttemptService _loginAttempts;
        private readonly ITotpService _totp;
        private readonly IFieldEncryptionService _encryption;
        private readonly ILogger _securityLog;

        public Handler(
            IUserRepository userRepository,
            ITokenService tokenService,
            IPasswordHasherService passwordHasher,
            ILoginAttemptService loginAttempts,
            ITotpService totp,
            IFieldEncryptionService encryption,
            ILoggerFactory loggerFactory)
        {
            _userRepository = userRepository;
            _tokenService = tokenService;
            _passwordHasher = passwordHasher;
            _loginAttempts = loginAttempts;
            _totp = totp;
            _encryption = encryption;
            _securityLog = loggerFactory.CreateLogger("Security");
        }

        public async Task<Result<AuthResponse>> Handle(LoginCommand command, CancellationToken cancellationToken)
        {
            var email = InputSanitizer.NormalizeEmail(command.Dto.Email);

            if (await _loginAttempts.IsLockedAsync(email, cancellationToken))
            {
                _securityLog.LogWarning("Login blocked: account locked after repeated failures. EmailHash={EmailHash}", EmailHash(email));
                return Result.Failure<AuthResponse>(Error.AccountLocked);
            }

            var user = await _userRepository.GetUserByEmail(email, cancellationToken);

            if (user is null)
            {
                _passwordHasher.SimulateVerify(command.Dto.Password);
                await _loginAttempts.RegisterFailureAsync(email, cancellationToken);
                _securityLog.LogWarning("Login failed: unknown email. EmailHash={EmailHash}", EmailHash(email));
                return Result.Failure<AuthResponse>(Error.InvalidCredentials);
            }

            if (!_passwordHasher.Verify(command.Dto.Password, user.Password))
            {
                await _loginAttempts.RegisterFailureAsync(email, cancellationToken);
                _securityLog.LogWarning("Login failed: wrong password. UserId={UserId}", user.Id);
                return Result.Failure<AuthResponse>(Error.InvalidCredentials);
            }

            var mfaVerified = false;
            if (user.MfaEnabled && !string.IsNullOrEmpty(user.MfaSecret))
            {
                if (string.IsNullOrWhiteSpace(command.Dto.MfaCode))
                {
                    // Senha certa, falta o segundo fator: o front pede o código e repete o login
                    return Result<AuthResponse>.Success(new AuthResponse(
                        Token: string.Empty, Email: user.Email, UserName: user.Name, MfaRequired: true));
                }

                var secret = _encryption.Decrypt(user.MfaSecret);
                if (!await _totp.VerifyAsync(user.Id, secret, command.Dto.MfaCode, cancellationToken))
                {
                    await _loginAttempts.RegisterFailureAsync(email, cancellationToken);
                    _securityLog.LogWarning("Login failed: invalid MFA code. UserId={UserId}", user.Id);
                    return Result.Failure<AuthResponse>(Error.InvalidMfaCode);
                }

                mfaVerified = true;
            }

            await _loginAttempts.ResetAsync(email, cancellationToken);
            _securityLog.LogInformation("Login succeeded. UserId={UserId} Mfa={Mfa}", user.Id, mfaVerified);

            var response = new AuthResponse(
                Token: _tokenService.Create(user, mfaVerified),
                Email: user.Email,
                UserName: user.Name
            );

            return Result<AuthResponse>.Success(response);
        }

        // Nunca grava o e-mail em texto puro no log: só um hash curto para correlacionar tentativas
        private static string EmailHash(string email) =>
            Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(email)))[..12];
    }
}
