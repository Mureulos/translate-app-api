using MediatR;
using Microsoft.Extensions.Logging;
using translate_app.Domain.Abstractions;
using translate_app.Domain.Repositories;
using translate_app.Domain.Services;

namespace translate_app.Application.UseCases.Auth.Mfa;

public sealed record MfaSetupResponse(string Secret, string OtpAuthUri);
public sealed record MfaStatusResponse(bool MfaEnabled);

/// <summary>Passo 1: gera um segredo novo (ainda desativado) para o usuário cadastrar no app autenticador.</summary>
public sealed record SetupMfaCommand(int UserId) : IRequest<Result<MfaSetupResponse>>;

/// <summary>Passo 2: confirma com um código do app e liga o MFA.</summary>
public sealed record EnableMfaCommand(int UserId, string Code) : IRequest<Result<MfaStatusResponse>>;

/// <summary>Desliga o MFA. Exige senha e um código válido.</summary>
public sealed record DisableMfaCommand(int UserId, string Password, string Code) : IRequest<Result<MfaStatusResponse>>;

public sealed class MfaHandlers(
    IUserRepository users,
    ITotpService totp,
    IFieldEncryptionService encryption,
    IPasswordHasherService passwordHasher,
    ILoggerFactory loggerFactory) :
    IRequestHandler<SetupMfaCommand, Result<MfaSetupResponse>>,
    IRequestHandler<EnableMfaCommand, Result<MfaStatusResponse>>,
    IRequestHandler<DisableMfaCommand, Result<MfaStatusResponse>>
{
    private static readonly Error UserNotFound = new("User.NotFound", "User not found", ErrorType.NotFound);
    // 400 (e não 401) para o front não entender como sessão expirada e deslogar o usuário
    private static readonly Error WrongCode = new("Mfa.InvalidCode", "Invalid verification code.", ErrorType.Validation);
    private static readonly Error WrongPasswordOrCode = new("Mfa.InvalidCredentials", "Wrong password or verification code.", ErrorType.Validation);
    private readonly ILogger _securityLog = loggerFactory.CreateLogger("Security");

    public async Task<Result<MfaSetupResponse>> Handle(SetupMfaCommand command, CancellationToken cancellationToken)
    {
        var user = await users.GetUserById(command.UserId, cancellationToken);
        if (user is null) return Result.Failure<MfaSetupResponse>(UserNotFound);

        if (user.MfaEnabled)
            return Result.Failure<MfaSetupResponse>(new Error("Mfa.AlreadyEnabled",
                "MFA is already enabled. Disable it first to generate a new key.", ErrorType.Conflict));

        var secret = totp.GenerateSecret();
        await users.UpdateMfa(user.Id, enabled: false, encryption.Encrypt(secret), cancellationToken);

        _securityLog.LogInformation("MFA setup started. UserId={UserId}", user.Id);
        return Result.Success(new MfaSetupResponse(secret, totp.BuildOtpAuthUri(secret, user.Email)));
    }

    public async Task<Result<MfaStatusResponse>> Handle(EnableMfaCommand command, CancellationToken cancellationToken)
    {
        var user = await users.GetUserById(command.UserId, cancellationToken);
        if (user is null) return Result.Failure<MfaStatusResponse>(UserNotFound);

        if (string.IsNullOrEmpty(user.MfaSecret))
            return Result.Failure<MfaStatusResponse>(new Error("Mfa.NotSetUp",
                "Call the MFA setup endpoint first.", ErrorType.Validation));

        if (!await totp.VerifyAsync(user.Id, encryption.Decrypt(user.MfaSecret), command.Code, cancellationToken))
        {
            _securityLog.LogWarning("MFA enable failed: invalid code. UserId={UserId}", user.Id);
            return Result.Failure<MfaStatusResponse>(WrongCode);
        }

        await users.UpdateMfa(user.Id, enabled: true, user.MfaSecret, cancellationToken);
        _securityLog.LogInformation("MFA enabled. UserId={UserId}", user.Id);
        return Result.Success(new MfaStatusResponse(true));
    }

    public async Task<Result<MfaStatusResponse>> Handle(DisableMfaCommand command, CancellationToken cancellationToken)
    {
        var user = await users.GetUserById(command.UserId, cancellationToken);
        if (user is null) return Result.Failure<MfaStatusResponse>(UserNotFound);

        if (!user.MfaEnabled || string.IsNullOrEmpty(user.MfaSecret))
            return Result.Success(new MfaStatusResponse(false));

        if (!passwordHasher.Verify(command.Password, user.Password) ||
            !await totp.VerifyAsync(user.Id, encryption.Decrypt(user.MfaSecret), command.Code, cancellationToken))
        {
            _securityLog.LogWarning("MFA disable failed: wrong password or code. UserId={UserId}", user.Id);
            return Result.Failure<MfaStatusResponse>(WrongPasswordOrCode);
        }

        await users.UpdateMfa(user.Id, enabled: false, encryptedSecret: null, cancellationToken);
        _securityLog.LogWarning("MFA disabled. UserId={UserId}", user.Id);
        return Result.Success(new MfaStatusResponse(false));
    }
}
