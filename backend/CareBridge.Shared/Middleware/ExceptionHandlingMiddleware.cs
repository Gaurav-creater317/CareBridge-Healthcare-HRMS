using System.Net;
using System.Text.Json;
using CareBridge.Shared.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CareBridge.Shared.Middleware;

public sealed record ApiErrorDetail(
    int StatusCode,
    string Message,
    Dictionary<string, string[]>? Errors = null);

public interface IExceptionMapper
{
    ApiErrorDetail? Map(Exception exception);
}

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
        ApiErrorDetail? mapped = null;

        if (exception is ValidationException validationEx)
        {
            mapped = new ApiErrorDetail(
                validationEx.StatusCode,
                validationEx.Message,
                validationEx.Errors.Count > 0 ? validationEx.Errors : null);
        }
        else if (exception is AppException appEx)
        {
            mapped = new ApiErrorDetail(appEx.StatusCode, appEx.Message);
        }
        else
        {
            var mapper = context.RequestServices.GetService<IExceptionMapper>();
            mapped = mapper?.Map(exception);
        }

        var statusCode = mapped?.StatusCode ?? (int)HttpStatusCode.InternalServerError;
        var message = mapped?.Message ?? "An unexpected error occurred. Please try again later.";
        var errors = mapped?.Errors;

        if (mapped is null)
        {
            _logger.LogError(
                exception,
                "Unhandled exception for {Method} {Path} [CorrelationId: {CorrelationId}]",
                context.Request.Method,
                context.Request.Path,
                context.TraceIdentifier);
        }

        if (context.Response.HasStarted)
        {
            return;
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
