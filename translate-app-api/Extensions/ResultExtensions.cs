using Microsoft.AspNetCore.Mvc;
using translate_app.Domain.Abstractions;

namespace translate_app.Api.Extensions;

public static class ResultExtensions
{
    public static IActionResult ToActionResult<T>(this ControllerBase controller, Result<T> result)
    {
        if (result is null)
            return controller.Problem(statusCode: StatusCodes.Status500InternalServerError, title: "Server Error");

        if (result.IsSuccess)
            return controller.Ok(result.Value);

        var statusCode = MapStatusCode(result.Error.Type);

        // Erros 500 não expõem detalhes internos para o cliente
        var detail = statusCode >= 500 ? "An unexpected error occurred." : result.Error.Message;

        return controller.Problem(
            statusCode: statusCode,
            title: "Request Failed",
            detail: detail,
            type: result.Error.Code
        );
    }

    private static int MapStatusCode(ErrorType errorType) => errorType switch
    {
        ErrorType.Validation => StatusCodes.Status400BadRequest,
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorType.Forbidden => StatusCodes.Status403Forbidden,
        ErrorType.TooManyRequests => StatusCodes.Status429TooManyRequests,
        _ => StatusCodes.Status500InternalServerError
    };
}
