using System.Text.Json.Serialization;
using CareBridge.ClinicalService.Application.Interfaces;
using CareBridge.ClinicalService.Application.Services;
using CareBridge.ClinicalService.Infrastructure.Clients;
using CareBridge.ClinicalService.Infrastructure.Data;
using CareBridge.ClinicalService.Infrastructure.Repositories;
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

builder.Services.AddDbContext<ClinicalDbContext>(options =>
    options.UseSqlServer(connectionString, sql =>
        sql.MigrationsHistoryTable("__EFMigrationsHistory_Clinical", "clinical")));

builder.Services.AddHttpContextAccessor();
builder.Services.AddTransient<InternalServiceHeaderHandler>();

builder.Services.AddHttpClient<IIdentityInternalClient, IdentityInternalClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["ServiceUrls:IdentityService"] ?? "http://localhost:5101");
    client.Timeout = TimeSpan.FromSeconds(10);
}).AddHttpMessageHandler<InternalServiceHeaderHandler>();

builder.Services.AddHttpClient<IPatientInternalClient, PatientInternalClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["ServiceUrls:PatientService"] ?? "http://localhost:5102");
    client.Timeout = TimeSpan.FromSeconds(10);
}).AddHttpMessageHandler<InternalServiceHeaderHandler>();

builder.Services.AddHttpClient<IAppointmentInternalClient, AppointmentInternalClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["ServiceUrls:AppointmentService"] ?? "http://localhost:5103");
    client.Timeout = TimeSpan.FromSeconds(10);
}).AddHttpMessageHandler<InternalServiceHeaderHandler>();

builder.Services.AddScoped<IClinicalRepository, ClinicalRepository>();
builder.Services.AddScoped<IEncounterAppService, EncounterAppService>();
builder.Services.AddScoped<IVitalAppService, VitalAppService>();
builder.Services.AddScoped<ISoapNoteAppService, SoapNoteAppService>();
builder.Services.AddScoped<IPrescriptionAppService, PrescriptionAppService>();
builder.Services.AddScoped<InternalServiceAuthFilter>();

builder.Services.AddCareBridgeJwtAuthentication(builder.Configuration);
builder.Services.AddAuthorization();
builder.Services.AddCareBridgeSwagger(
    "CareBridge ClinicalService API",
    "Consolidated Clinical Domain managing Encounters, Vitals, SOAP Notes (sign/lock/amendments), and Prescriptions.");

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
        var dbContext = services.GetRequiredService<ClinicalDbContext>();
        await dbContext.Database.MigrateAsync();

        var identityClient = services.GetRequiredService<IIdentityInternalClient>();
        var patientClient = services.GetRequiredService<IPatientInternalClient>();
        await ClinicalSeeder.SeedAsync(dbContext, identityClient, patientClient);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "An error occurred while migrating or seeding CareBridge.ClinicalService.");
    }
}

app.Run();
