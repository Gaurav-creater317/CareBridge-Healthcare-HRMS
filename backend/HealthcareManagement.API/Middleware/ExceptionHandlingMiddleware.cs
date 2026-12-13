using System.Net;
using System.Text.Json;
using HealthcareManagement.Application.Exceptions;

namespace HealthcareManagement.API.Middleware;

/// <summary>
/// Centralized exception middleware that converts known application exceptions and
/// unexpected runtime failures into clean JSON responses without exposing sensitive details.
/// </summary>
public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var statusCode = (int)HttpStatusCode.InternalServerError;
        var message = "An unexpected error occurred. Please try again later.";
        Dictionary<string, string[]>? errors = null;

        if (exception is AppException appEx)
        {
            statusCode = appEx.StatusCode;
            message = appEx.Message;
            if (appEx is ValidationException validationEx && validationEx.Errors.Count > 0)
            {
                errors = validationEx.Errors;
            }
        }
        else
        {
            // Log unexpected error type & message without logging patient payloads
            _logger.LogError(exception, "Unhandled exception occurred for {Method} {Path}",
                context.Request.Method, context.Request.Path);
        }

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = statusCode;

        var payload = new
        {
            statusCode,
            message,
            errors
        };

        var json = JsonSerializer.Serialize(payload, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        await context.Response.WriteAsync(json);
    }
}
