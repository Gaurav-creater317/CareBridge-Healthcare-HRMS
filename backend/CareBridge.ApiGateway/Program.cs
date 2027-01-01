using System.Text.Json;
using System.Threading.RateLimiting;
using CareBridge.Shared.Extensions;
using CareBridge.Shared.Middleware;
using Microsoft.AspNetCore.RateLimiting;
using Yarp.ReverseProxy.Forwarder;
using Yarp.ReverseProxy.Transforms;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCareBridgeJwtAuthentication(builder.Configuration);

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AuthenticatedUser", policy =>
        policy.RequireAuthenticatedUser());
    options.AddPolicy("AdminOnly", policy =>
        policy.RequireRole("Admin"));
    options.AddPolicy("AdminOrDoctor", policy =>
        policy.RequireRole("Admin", "Doctor"));
});

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? ["http://localhost:5173", "http://localhost:4173"];

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendPolicy", policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .WithExposedHeaders("X-Correlation-Id", "Content-Disposition");
    });
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        if (context.HttpContext.Response.HasStarted)
        {
            return;
        }

        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        context.HttpContext.Response.ContentType = "application/json";

        var payload = JsonSerializer.Serialize(new
        {
            statusCode = StatusCodes.Status429TooManyRequests,
            message = "Rate limit exceeded. Please wait a moment and try again.",
            errors = (object?)null
        });

        await context.HttpContext.Response.WriteAsync(payload, cancellationToken);
    };

    options.AddPolicy("auth-limiter", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 25,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));

    options.AddPolicy("ai-limiter", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 30,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));

    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 300,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});

builder.Services.AddCareBridgeSwagger(
    "CareBridge API Gateway",
    "Centralized Swagger documentation and YARP Reverse Proxy entry point for all CareBridge microservices.");

builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"))
    .AddTransforms(transformBuilderContext =>
    {
        transformBuilderContext.AddRequestHeaderRemove("X-Internal-Service-Key");
        transformBuilderContext.AddRequestHeaderRemove("X-User-Id");
        transformBuilderContext.AddRequestHeaderRemove("X-User-Role");
        transformBuilderContext.AddResponseHeaderRemove("Access-Control-Allow-Origin");
        transformBuilderContext.AddResponseHeaderRemove("Access-Control-Allow-Credentials");
        transformBuilderContext.AddResponseHeaderRemove("Access-Control-Allow-Headers");
        transformBuilderContext.AddResponseHeaderRemove("Access-Control-Allow-Methods");
    });

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseCors("FrontendPolicy");

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "API Gateway (Health)");
        options.SwaggerEndpoint("/swagger-docs/identity/swagger.json", "1. IdentityService (:5101)");
        options.SwaggerEndpoint("/swagger-docs/patient/swagger.json", "2. PatientService (:5102)");
        options.SwaggerEndpoint("/swagger-docs/appointment/swagger.json", "3. AppointmentService (:5103)");
        options.SwaggerEndpoint("/swagger-docs/clinical/swagger.json", "4. ClinicalService (:5104)");
        options.SwaggerEndpoint("/swagger-docs/billing/swagger.json", "5. BillingService (:5105)");
        options.SwaggerEndpoint("/swagger-docs/hrms/swagger.json", "6. HrmsService (:5106)");
    });
}

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapGet("/health", () => Results.Ok(new
{
    service = "CareBridge.ApiGateway",
    status = "Healthy",
    port = 5000,
    timestampUtc = DateTime.UtcNow
})).AllowAnonymous();

app.MapReverseProxy(proxyPipeline =>
{
    proxyPipeline.Use(async (context, next) =>
    {
        await next();

        var forwarderError = context.Features.Get<IForwarderErrorFeature>();
        if (forwarderError is not null && !context.Response.HasStarted)
        {
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            context.Response.ContentType = "application/json";

            var payload = JsonSerializer.Serialize(new
            {
                statusCode = StatusCodes.Status503ServiceUnavailable,
                message = "The requested downstream service is temporarily unavailable.",
                correlationId = context.TraceIdentifier,
                errors = (object?)null
            });

            await context.Response.WriteAsync(payload);
        }
    });
});

app.Run();
