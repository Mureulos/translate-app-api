using MediatR;
using translate_app.Application.UseCases.User.Entities.Response;
using translate_app.Domain.Abstractions;
using translate_app.Domain.Repositories;

namespace translate_app.Application.UseCases.User.GetUserByEmail
{
    public sealed class Handler : IRequestHandler<GetUserByEmailQuery, Result<Response>>
    {
        private readonly IUserRepository _userRepository;
        public Handler(IUserRepository userRepository)
        {
            _userRepository = userRepository;
        }

        public async Task<Result<Response>> Handle(GetUserByEmailQuery command, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (command.UserEmail == null)
                return Result.Failure<Response>(new Error("User.MissingData", "User email not found", ErrorType.Validation));

            var user = await _userRepository.GetUserByEmail(InputSanitizer.NormalizeEmail(command.UserEmail), cancellationToken);

            if (user == null)
                return Result.Failure<Response>(new Error("User.NotFound", "User not found", ErrorType.NotFound));

            var userResponse = new UserResponse
            {
                Id = user.Id,
                Name = user.Name,
                LastName = user.LastName,
                Email = user.Email,
                Role = user.Role,
                DefaultLanguage = user.DefaultLanguage,
                CreateAt = user.CreateAt,
                MfaEnabled = user.MfaEnabled
            };

            return Result.Success(new Response(userResponse));
        }
    }
}
