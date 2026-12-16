using MediatR;
using translate_app.Domain.Abstractions;
using translate_app.Domain.Services;

namespace translate_app.application.UseCases.Translation.TranslateFile
{
    public sealed class Handler: IRequestHandler<ExtractTextFromFileCommand, Result<Response>>
    {
        private readonly IUploadFile _extractTextFromFileService;

        public Handler(IUploadFile extractTextFromFileService)
        {
            _extractTextFromFileService = extractTextFromFileService;
        }

        public async Task<Result<Response>> Handle(ExtractTextFromFileCommand command, CancellationToken cancellationToken)
        {
            var uploadFileResult = await _extractTextFromFileService.ExtractFileAsync(command.File);
            
            if (!uploadFileResult.Success)
                return Result.Failure<Response>(new Error("Upload.Failed", uploadFileResult.ErrorMessage, ErrorType.Validation));
            
            
            return Result.Success(new Response(uploadFileResult));
        }
    }
}

