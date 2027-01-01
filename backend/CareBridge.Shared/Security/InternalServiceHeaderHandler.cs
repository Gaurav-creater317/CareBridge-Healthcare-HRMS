using CareBridge.Shared.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace CareBridge.Shared.Security;

public class InternalServiceHeaderHandler : DelegatingHandler
{
    private readonly IConfiguration _configuration;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public InternalServiceHeaderHandler(
        IConfiguration configuration,
        IHttpContextAccessor httpContextAccessor)
    {
        _configuration = configuration;
        _httpContextAccessor = httpContextAccessor;
    }

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var headerName = _configuration["InternalServiceAuth:HeaderName"] ?? "X-Internal-Service-Key";
        var configuredKey = _configuration["InternalServiceAuth:ApiKey"];
        var apiKey = !string.IsNullOrWhiteSpace(configuredKey)
            ? configuredKey.Trim()
            : Environment.GetEnvironmentVariable("INTERNAL_SERVICE_API_KEY");

        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            request.Headers.Remove(headerName);
            request.Headers.TryAddWithoutValidation(headerName, apiKey);
        }

        var correlationId = _httpContextAccessor.HttpContext?.TraceIdentifier;
        if (!string.IsNullOrWhiteSpace(correlationId))
        {
            request.Headers.Remove(CorrelationIdMiddleware.HeaderName);
            request.Headers.TryAddWithoutValidation(CorrelationIdMiddleware.HeaderName, correlationId);
        }

        return base.SendAsync(request, cancellationToken);
    }
}
