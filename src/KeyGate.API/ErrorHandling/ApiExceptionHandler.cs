using FluentValidation;
using KeyGate.Core.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Abstractions;

namespace KeyGate.API.ErrorHandling;

/// <summary>
/// Turns the administrative API's exceptions into ProblemDetails. What is unexpected becomes a 500 that says
/// nothing about the cause; the trace id links it to the log.
/// </summary>
public class ApiExceptionHandler(IProblemDetailsService problems, ILogger<ApiExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (!httpContext.ReadOriginalPath().StartsWithSegments("/api"))
        {
            return false;
        }

        var problem = CreateProblem(exception);
        httpContext.Response.StatusCode = problem.Status!.Value;
        if (problem.Status == StatusCodes.Status500InternalServerError)
        {
            logger.RecordUnexpectedFailure(httpContext, exception);
        }

        var written = await problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem
        });
        if (!written)
        {
            // The caller asked for a media type the writer does not produce; it still gets the problem.
            await httpContext.Response.WriteAsJsonAsync(
                problem, problem.GetType(), options: null, "application/problem+json", cancellationToken);
        }

        return true;
    }

    private static ProblemDetails CreateProblem(Exception exception) => exception switch
    {
        ValidationException validation => new HttpValidationProblemDetails(
            validation.Errors
                .GroupBy(error => error.PropertyName)
                .ToDictionary(group => group.Key, group => group.Select(error => error.ErrorMessage).ToArray()))
        {
            Status = StatusCodes.Status400BadRequest
        },
        ResourceNotFoundException => new ProblemDetails
        {
            Status = StatusCodes.Status404NotFound,
            Detail = exception.Message
        },
        ConflictException => new ProblemDetails { Status = StatusCodes.Status409Conflict, Detail = exception.Message },
        OpenIddictExceptions.ConcurrencyException => new ProblemDetails
        {
            Status = StatusCodes.Status409Conflict,
            Detail = "The data was changed by another operation. Try again."
        },
        _ => new ProblemDetails { Status = StatusCodes.Status500InternalServerError }
    };
}
