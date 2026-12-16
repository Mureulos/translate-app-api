using MediatR;
using Microsoft.Extensions.Logging;
using translate_app.Application.UseCases.User.Entities.Response;
using translate_app.Domain.Abstractions;
using translate_app.Domain.Repositories;
using translate_app.Domain.Services;

namespace translate_app.Application.UseCases.User.UpdateUser;

public sealed class Handler : IRequestHandler<UpdateUserCommand, Result<Response>>
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasherService _passwordHasher;
    private readonly ILanguageRepository _languageRepository;
    private readonly ILogger _securityLog;

    public Handler(IUserRepository userRepository, IPasswordHasherService passwordHasher,
        ILanguageRepository languageRepository, ILoggerFactory loggerFactory)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _languageRepository = languageRepository;
        _securityLog = loggerFactory.CreateLogger("Security");
    }

    public async Task<Result<Response>> Handle(UpdateUserCommand command, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (command.Dto is null)
            return Result.Failure<Response>(new Error("User.MissingData", "Data not found", ErrorType.Validation));

        var current = await _userRepository.GetUserById(command.Id, cancellationToken);
        if (current is null)
            return Result.Failure<Response>(new Error("User.NotFound", "User id not found", ErrorType.NotFound));

        var dto = command.Dto;
        dto.Name = InputSanitizer.Clean(dto.Name);
        dto.LastName = InputSanitizer.Clean(dto.LastName);
        dto.Email = string.IsNullOrWhiteSpace(dto.Email) ? null : InputSanitizer.NormalizeEmail(dto.Email);

        if (string.IsNullOrEmpty(dto.Name))
            return Result.Failure<Response>(new Error("User.NameMissing", "Name is required", ErrorType.Validation));

        var changingEmail = dto.Email is not null && dto.Email != current.Email;
        var changingPassword = !string.IsNullOrEmpty(dto.NewPassword);

        // Trocar e-mail ou senha exige a senha atual (protege contra sessão sequestrada)
        if ((changingEmail || changingPassword) &&
            !_passwordHasher.Verify(dto.CurrentPassword ?? string.Empty, current.Password))
        {
            _securityLog.LogWarning("Profile change refused: wrong current password. UserId={UserId}", current.Id);
            return Result.Failure<Response>(new Error("User.CurrentPasswordInvalid",
                "The current password is required to change email or password.", ErrorType.Validation));
        }

        if (changingEmail && await _userRepository.GetUserByEmail(dto.Email!, cancellationToken) is not null)
            return Result.Failure<Response>(new Error("Auth.EmailConflict", "This email is already in use", ErrorType.Conflict));

        var language = await _languageRepository.GetLanguageById(dto.DefaultLanguage, cancellationToken);
        if (language is null)
            return Result.Failure<Response>(new Error("Language.NotFound", "Default language not found", ErrorType.NotFound));

        dto.NewPassword = changingPassword ? _passwordHasher.Hash(dto.NewPassword!) : null;

        var user = await _userRepository.UpdateUser(command.Id, dto, cancellationToken);
        if (user is null)
            return Result.Failure<Response>(new Error("User.NotFound", "User id not found", ErrorType.NotFound));

        if (changingEmail || changingPassword)
            _securityLog.LogInformation("Credentials changed. UserId={UserId} Email={EmailChanged} Password={PasswordChanged}",
                user.Id, changingEmail, changingPassword);

        var userResponse = new UserResponse
        {
            Id = user.Id,
            Name = user.Name,
            LastName = user.LastName,
            Email = user.Email,
            Role = user.Role,
            DefaultLanguage = user.DefaultLanguage,
            MfaEnabled = user.MfaEnabled,
            CreateAt = user.CreateAt
        };

        return Result.Success(new Response(userResponse));
    }
}
