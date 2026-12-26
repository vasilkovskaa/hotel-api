using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Hotel.Api.Errors;

public class AppExceptionHandler(
    IProblemDetailsService problemDetails,
    ILogger<AppExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context, Exception exception, CancellationToken ct)
    {
        var (status, title) = exception switch
        {
            NotFoundException => (404, "Запис не знайдено"),
            ConflictException => (409, "Конфлікт зі станом даних"),
            BusinessRuleException => (422, "Порушено правило предметної області"),
            _ => (500, "Внутрішня помилка сервера")
        };

        if (status == 500)
            logger.LogError(exception, "Необроблений виняток");
        else
            logger.LogWarning("{Status}: {Message}", status, exception.Message);

        context.Response.StatusCode = status;

        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = status == 500 ? null : exception.Message
            }
        });
    }
}