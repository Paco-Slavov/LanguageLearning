using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Polyglot.Application.Common;

namespace Polyglot.Web.Infrastructure;

/// <summary>Централизирана обработка на грешки: всички отговори са във формат ProblemDetails със съобщение на български.</summary>
public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) => _logger = logger;

    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var problem = new ProblemDetails { Instance = context.Request.Path };

        switch (exception)
        {
            case NotFoundException nf:
                problem.Status = StatusCodes.Status404NotFound;
                problem.Title = nf.Message;
                break;

            case ValidationFailedException vf:
                problem.Status = StatusCodes.Status400BadRequest;
                problem.Title = vf.Message;
                if (vf.Errors.Count > 0) problem.Extensions["errors"] = vf.Errors;
                break;

            case ConflictException cf:
                problem.Status = StatusCodes.Status409Conflict;
                problem.Title = cf.Message;
                if (cf.Details != null) problem.Extensions["details"] = cf.Details;
                break;

            case DbUpdateException db:
                _logger.LogWarning(db, "Грешка при запис в базата данни.");
                problem.Status = StatusCodes.Status409Conflict;
                problem.Title = "Записът не може да бъде запазен (възможен дубликат или свързани данни). Обновете страницата и опитайте отново.";
                break;

            case OperationCanceledException:
                return true; // клиентът е прекъснал заявката

            default:
                _logger.LogError(exception, "Необработена грешка при {Method} {Path}", context.Request.Method, context.Request.Path);
                problem.Status = StatusCodes.Status500InternalServerError;
                problem.Title = "Възникна вътрешна грешка. Проверете връзката със SQL Server и логовете на приложението.";
                break;
        }

        context.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
        await context.Response.WriteAsJsonAsync(problem, cancellationToken);
        return true;
    }
}
