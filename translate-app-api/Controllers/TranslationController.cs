using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using translate_app.Api.Extensions;
using translate_app.Api.Security;
using translate_app.application.UseCases.Translation.DeleteSavedTranslation;
using translate_app.Application.UseCases.Translation.Entities.DTOs;
using translate_app.application.UseCases.Translation.GetSavedTranslations;
using translate_app.application.UseCases.Translation.SaveTranslation;
using translate_app.Application.UseCases.Translation.Translate;
using translate_app.application.UseCases.Translation.TranslateFile;
using translate_app.Domain.Entities.DTOs;
using translate_app.Infrastructure.Services;

namespace translate_app.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
public class TranslationController: ControllerBase
{
    private readonly IMediator _mediator;

    public TranslationController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost]
    [EnableRateLimiting(RateLimitPolicies.Translate)]
    public async Task<IActionResult> TranslateText([FromBody] TranslationDto request, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new TranslateTextCommand(request), cancellationToken);
        return this.ToActionResult(result);
    }

    [Authorize]
    [HttpPost("from-file")]
    [EnableRateLimiting(RateLimitPolicies.Upload)]
    [RequestSizeLimit(UploadFile.MaxFileSizeBytes + 64 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = UploadFile.MaxFileSizeBytes + 64 * 1024)]
    public async Task<IActionResult> TranslateFromFile(
        IFormFile file,
        [FromForm] int targetLanguageId,
        [FromForm] int? sourceLanguageId,
        [FromForm] string? contextTag,
        CancellationToken cancellationToken)
    {
        var extractResult = await _mediator.Send(new ExtractTextFromFileCommand(file), cancellationToken);

        if (!extractResult.IsSuccess)
            return this.ToActionResult(extractResult);

        var textDto = new TranslationDto
        {
            Text = extractResult.Value.response.ExtractedContent,
            SourceLanguageId = sourceLanguageId,
            TargetLanguageId = targetLanguageId,
            ContextTag = contextTag ?? "general"
        };

        var translateResult = await _mediator.Send(new TranslateTextCommand(textDto), cancellationToken);

        return this.ToActionResult(translateResult);
    }

    [Authorize]
    [HttpPost("save")]
    public async Task<IActionResult> SaveTranslation([FromBody] SaveTranslationDto request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();

        var result = await _mediator.Send(new SaveTranslationCommand(request, userId.Value), cancellationToken);
        return this.ToActionResult(result);
    }

    [Authorize]
    [HttpGet("save")]
    public async Task<IActionResult> GetSavedTranslations(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();

        var result = await _mediator.Send(new GetSavedTranslationsQuery(userId.Value), cancellationToken);
        return this.ToActionResult(result);
    }

    [Authorize]
    [HttpDelete("save/{id:int}")]
    public async Task<IActionResult> DeleteSavedTranslation(int id, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();

        var result = await _mediator.Send(new DeleteSavedTranslationCommand(id, userId.Value), cancellationToken);
        return this.ToActionResult(result);
    }
}
