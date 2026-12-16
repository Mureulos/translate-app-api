using MediatR;
using translate_app.Domain.Abstractions;
using translate_app.Domain.Repositories;

namespace translate_app.application.UseCases.Translation.DeleteSavedTranslation;

public sealed class Handler: IRequestHandler<DeleteSavedTranslationCommand, Result<Response>> 
{

    private readonly ITranslationRepository _translationRepository;

    public Handler(ITranslationRepository translationRepository)
    {
        _translationRepository = translationRepository;
    }

    public async Task<Result<Response>> Handle(DeleteSavedTranslationCommand command, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
            
        var notFound = new Error("Translation.NotFound", "Translation not found", ErrorType.NotFound);

        if (command.SavedTranslationId <= 0)
            return Result.Failure<Response>(notFound);

        var deleted = await _translationRepository.DeleteSavedTranslation(command.SavedTranslationId, command.UserId, cancellationToken);
        if (!deleted)
            return Result.Failure<Response>(notFound);
        
        return Result.Success(new Response());
    }
}