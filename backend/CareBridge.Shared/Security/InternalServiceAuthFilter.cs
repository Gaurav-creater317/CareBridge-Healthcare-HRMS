using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Configuration;

namespace CareBridge.Shared.Security;

public class InternalServiceAuthFilter : IAsyncActionFilter
{
    private readonly IConfiguration _configuration;

    public InternalServiceAuthFilter(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var headerName = _configuration["InternalServiceAuth:HeaderName"] ?? "X-Internal-Service-Key";
        var configuredKey = _configuration["InternalServiceAuth:ApiKey"];
        var expectedKey = !string.IsNullOrWhiteSpace(configuredKey)
            ? configuredKey.Trim()
            : Environment.GetEnvironmentVariable("INTERNAL_SERVICE_API_KEY");

        if (string.IsNullOrWhiteSpace(expectedKey))
        {
            context.Result = new ObjectResult(new
            {
                statusCode = StatusCodes.Status503ServiceUnavailable,
                message = "Internal service authentication key is not configured.",
                errors = (object?)null
            })
            {
                StatusCode = StatusCodes.Status503ServiceUnavailable
            };
            return;
        }

        if (!context.HttpContext.Request.Headers.TryGetValue(headerName, out var providedValues))
        {
            context.Result = new UnauthorizedObjectResult(new
            {
                statusCode = StatusCodes.Status401Unauthorized,
                message = "Missing internal service authentication credential.",
                errors = (object?)null
            });
            return;
        }

        var providedKey = providedValues.ToString().Trim();
        var expectedBytes = Encoding.UTF8.GetBytes(expectedKey);
        var providedBytes = Encoding.UTF8.GetBytes(providedKey);

        if (expectedBytes.Length != providedBytes.Length ||
            !CryptographicOperations.FixedTimeEquals(expectedBytes, providedBytes))
        {
            context.Result = new UnauthorizedObjectResult(new
            {
                statusCode = StatusCodes.Status401Unauthorized,
                message = "Invalid internal service authentication credential.",
                errors = (object?)null
            });
            return;
        }

        await next();
    }
}
