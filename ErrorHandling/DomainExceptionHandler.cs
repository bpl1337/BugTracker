using BugTracker.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace BugTracker.ErrorHandling;

public class DomainExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService _problemDetailsService;

    // Получает сервис ProblemDetails через DI, чтобы формировать ответ с ошибкой.
    public DomainExceptionHandler(IProblemDetailsService problemDetailsService)
    {
        _problemDetailsService = problemDetailsService;
    }

    // Превращает доменное исключение в ответ ProblemDetails с нужным кодом; нужен, чтобы фронтенд получал понятное сообщение об ошибке.
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not DomainException domainException)
            return false;

        var status = GetStatusCode(domainException);
        httpContext.Response.StatusCode = status;

        return await _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Detail = domainException.Message
            }
        });
    }

    // Выбирает HTTP-статус по типу доменной ошибки: 403, 404 или 400; нужен для единообразных кодов ответа.
    private static int GetStatusCode(DomainException exception)
    {
        return exception switch
        {
            ForbiddenException => StatusCodes.Status403Forbidden,
            NotFoundException => StatusCodes.Status404NotFound,
            _ => StatusCodes.Status400BadRequest
        };
    }
}
