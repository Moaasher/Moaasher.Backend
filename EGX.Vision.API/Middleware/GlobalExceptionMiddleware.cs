using System.IO;
using System.Net;
using EGX.Vision.Application.Common.Exceptions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace EGX.Vision.API.Middleware;

public sealed class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task Invoke(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            if (context.Response.HasStarted)
            {
                throw;
            }

            var statusCode = exception switch
            {
                ValidationException => (int)HttpStatusCode.BadRequest,
                IdentityActionException => (int)HttpStatusCode.BadRequest,
                InvalidDataException => (int)HttpStatusCode.BadRequest,
                NotFoundException => (int)HttpStatusCode.NotFound,
                AuthenticationFailedException => (int)HttpStatusCode.Unauthorized,
                _ => (int)HttpStatusCode.InternalServerError
            };
            if (statusCode >= 500)
            {
                _logger.LogError(
                    exception,
                    "Unhandled request exception.");
            }

            ProblemDetails details;
            if (exception is ValidationException validationException)
            {
                var errors = validationException.Errors
                    .GroupBy(failure => failure.PropertyName)
                    .ToDictionary(
                        group => group.Key,
                        group => group.Select(failure => failure.ErrorMessage).ToArray());
                details = new ValidationProblemDetails(errors)
                {
                    Status = statusCode,
                    Title = "Request validation failed."
                };
            }
            else if (exception is IdentityActionException identityException)
            {
                details = new ProblemDetails
                {
                    Status = statusCode,
                    Title = identityException.Title,
                    Extensions = { ["errors"] = identityException.Errors }
                };
            }
            else if (exception is InvalidDataException or NotFoundException)
            {
                details = new ProblemDetails
                {
                    Status = statusCode,
                    Title = exception.Message
                };
            }
            else if (exception is AuthenticationFailedException authenticationException)
            {
                details = new ProblemDetails
                {
                    Status = statusCode,
                    Title = authenticationException.Message
                };
            }
            else
            {
                details = new ProblemDetails
                {
                    Status = statusCode,
                    Title = "An unexpected error occurred."
                };
            }

            context.Response.StatusCode = statusCode;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsJsonAsync(
                details,
                context.RequestAborted);
        }
    }
}
