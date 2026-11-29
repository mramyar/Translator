using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Translator.Api.Exceptions;

namespace Translator.Api.Services;

public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(
        ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, detail) = exception switch
        {
            TranslationProviderTimeoutException =>
                (StatusCodes.Status504GatewayTimeout,
                 "Translation provider timeout",
                 "The translation provider took too long to respond."),

            TranslationProviderUnavailableException =>
                (StatusCodes.Status503ServiceUnavailable,
                 "Translation provider unavailable",
                 "The translation provider is temporarily unavailable."),

            TranslationProviderException =>
                (StatusCodes.Status502BadGateway,
                 "Translation provider error",
                 "The translation provider returned an invalid response."),

            ArgumentException or NotSupportedException =>
                (StatusCodes.Status400BadRequest,
                 "Invalid request",
                 exception.Message),

            _ =>
                (StatusCodes.Status500InternalServerError,
                 "An unexpected error occurred",
                 "An unexpected error occurred while processing your request.")
        };

        if (statusCode >= 500)
        {
            _logger.LogError(
                exception,
                "An error occurred while processing {Method} {Path}. TraceId: {TraceId}",
                httpContext.Request.Method,
                httpContext.Request.Path,
                httpContext.TraceIdentifier);
        }
        else if (statusCode == StatusCodes.Status400BadRequest)
        {
            _logger.LogWarning(
                "Request validation failed: {Message}",
                exception.Message);
        }
        else
        {
            _logger.LogInformation(
                "Request handled with status code {StatusCode}.",
                statusCode);
        }

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path
        };

        httpContext.Response.StatusCode = statusCode;

        await httpContext.Response.WriteAsJsonAsync(
            problemDetails,
            cancellationToken);

        return true;
    }
}