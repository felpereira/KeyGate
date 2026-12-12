using FluentValidation;
using KeyGate.Core.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Abstractions;

namespace KeyGate.API.ErrorHandling;

/// <summary>Turns the administrative API's exceptions into ProblemDetails.</summary>
public class ApiExceptionHandler(IProblemDetailsService problems) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var problem = CreateProblem(exception);
        if (problem is null || !httpContext.Request.Path.StartsWithSegments("/api"))
        {
            return false;
        }

        httpContext.Response.StatusCode = problem.Status!.Value;
        return await problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem
        });
    }

    private static ProblemDetails? CreateProblem(Exception exception) => exception switch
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
        _ => null
    };
}
