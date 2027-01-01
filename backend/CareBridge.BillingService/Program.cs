using System.Text.Json.Serialization;
using CareBridge.BillingService.Application.Interfaces;
using CareBridge.BillingService.Application.Services;
using CareBridge.BillingService.Infrastructure.Clients;
using CareBridge.BillingService.Infrastructure.Data;
using CareBridge.BillingService.Infrastructure.Repositories;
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

builder.Services.AddDbContext<BillingDbContext>(options =>
    options.UseSqlServer(connectionString, sql =>
        sql.MigrationsHistoryTable("__EFMigrationsHistory_Billing", "billing")));

builder.Services.AddHttpContextAccessor();
builder.Services.AddTransient<InternalServiceHeaderHandler>();

builder.Services.AddHttpClient<IPatientInternalClient, PatientInternalClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["ServiceUrls:PatientService"] ?? "http://localhost:5102");
    client.Timeout = TimeSpan.FromSeconds(10);
}).AddHttpMessageHandler<InternalServiceHeaderHandler>();

builder.Services.AddHttpClient<IClinicalInternalClient, ClinicalInternalClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["ServiceUrls:ClinicalService"] ?? "http://localhost:5104");
    client.Timeout = TimeSpan.FromSeconds(10);
}).AddHttpMessageHandler<InternalServiceHeaderHandler>();

builder.Services.AddScoped<IBillingRepository, BillingRepository>();
builder.Services.AddScoped<IFileStorageService, LocalFileStorageService>();
builder.Services.AddScoped<IPreAuthorizationService, PreAuthorizationAppService>();
builder.Services.AddScoped<IClaimService, ClaimAppService>();
builder.Services.AddScoped<InternalServiceAuthFilter>();

builder.Services.AddCareBridgeJwtAuthentication(builder.Configuration);
builder.Services.AddAuthorization();
builder.Services.AddCareBridgeSwagger(
    "CareBridge BillingService API",
    "Manages Pre-Authorizations, Insurance Claims, Payments, and Patient Statements.");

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
        var dbContext = services.GetRequiredService<BillingDbContext>();
        await dbContext.Database.MigrateAsync();

        var patientClient = services.GetRequiredService<IPatientInternalClient>();
        await BillingSeeder.SeedAsync(dbContext, patientClient);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "An error occurred while migrating or seeding CareBridge.BillingService.");
    }
}

app.Run();
