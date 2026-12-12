using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using StackVeil.Application.Common;

namespace StackVeil.API.Errors;

public sealed class ApiExceptionHandler(
    ILogger<ApiExceptionHandler> logger,
    IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (status, title) = exception switch
        {
            ResourceNotFoundException => (StatusCodes.Status404NotFound, "Resource not found."),
            ConflictException => (StatusCodes.Status409Conflict, "Request conflicts with existing data."),
            ValidationException => (StatusCodes.Status400BadRequest, "Request validation failed."),
            PostgresException { SqlState: PostgresErrorCodes.UniqueViolation or PostgresErrorCodes.ForeignKeyViolation } =>
                (StatusCodes.Status409Conflict, "Request conflicts with existing data."),
            PostgresException { SqlState: PostgresErrorCodes.CheckViolation } =>
                (StatusCodes.Status400BadRequest, "The requested values are invalid."),
            _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred.")
        };

        if (status >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Unhandled API error for {Path}.", httpContext.Request.Path);
        }
        else
        {
            logger.LogInformation("API request returned {StatusCode} for {Path}: {ErrorType}.",
                status, httpContext.Request.Path, exception.GetType().Name);
        }

        httpContext.Response.StatusCode = status;
        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = title,
                Instance = httpContext.Request.Path
            }
        });
    }
}
