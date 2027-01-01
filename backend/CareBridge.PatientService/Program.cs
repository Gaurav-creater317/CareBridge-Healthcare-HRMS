using System.Text.Json.Serialization;
using CareBridge.PatientService.Application.Interfaces;
using CareBridge.PatientService.Application.Services;
using CareBridge.PatientService.Infrastructure.Clients;
using CareBridge.PatientService.Infrastructure.Data;
using CareBridge.PatientService.Infrastructure.Repositories;
using CareBridge.Shared.AI;
using CareBridge.Shared.Extensions;
using CareBridge.Shared.Middleware;
using CareBridge.Shared.Security;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is missing.");

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddDbContext<PatientDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddHttpContextAccessor();
builder.Services.AddTransient<InternalServiceHeaderHandler>();

builder.Services.AddHttpClient<IIdentityInternalClient, IdentityInternalClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["ServiceUrls:IdentityService"] ?? "http://localhost:5101");
    client.Timeout = TimeSpan.FromSeconds(10);
}).AddHttpMessageHandler<InternalServiceHeaderHandler>();

builder.Services.AddHttpClient<IBillingInternalClient, BillingInternalClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["ServiceUrls:BillingService"] ?? "http://localhost:5105");
    client.Timeout = TimeSpan.FromSeconds(10);
}).AddHttpMessageHandler<InternalServiceHeaderHandler>();

builder.Services.AddHttpClient<GroqChatClient>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(45);
});

builder.Services.AddScoped<IPatientRepository, PatientRepository>();
builder.Services.AddScoped<IPatientService, PatientService>();
builder.Services.AddScoped<IAiDocumentExtractorService, AiDocumentExtractorService>();
builder.Services.AddScoped<InternalServiceAuthFilter>();

builder.Services.AddCareBridgeJwtAuthentication(builder.Configuration);
builder.Services.AddAuthorization();
builder.Services.AddCareBridgeSwagger(
    "CareBridge PatientService API",
    "Owns Patient demographics, PAT-YYYY-XXXX registration, Patient Portal profile, Insurance details, and Groq AI Intake.");

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? ["http://localhost:5000", "http://localhost:5173"];

builder.Services.AddCors(options =>
{
    options.AddPolicy("ServiceCors", policy =>
    {
        policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod();
    });
});

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("ServiceCors");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();
    try
    {
        var dbContext = services.GetRequiredService<PatientDbContext>();
        var identityClient = services.GetRequiredService<IIdentityInternalClient>();
        await PatientSchemaInitializer.InitializeAsync(dbContext, identityClient);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "An error occurred while initializing CareBridge.PatientService schema.");
    }
}

app.Run();
