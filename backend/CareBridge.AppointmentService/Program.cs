using System.Text.Json.Serialization;
using CareBridge.AppointmentService.Application.Interfaces;
using CareBridge.AppointmentService.Application.Services;
using CareBridge.AppointmentService.Infrastructure.Clients;
using CareBridge.AppointmentService.Infrastructure.Data;
using CareBridge.AppointmentService.Infrastructure.Repositories;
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

builder.Services.AddDbContext<AppointmentDbContext>(options =>
    options.UseSqlServer(connectionString, sql =>
        sql.MigrationsHistoryTable("__EFMigrationsHistory_Appointment", "appt")));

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

builder.Services.AddScoped<IAppointmentRepository, AppointmentRepository>();
builder.Services.AddScoped<IAppointmentAppService, AppointmentAppService>();
builder.Services.AddScoped<InternalServiceAuthFilter>();

builder.Services.AddCareBridgeJwtAuthentication(builder.Configuration);
builder.Services.AddAuthorization();
builder.Services.AddCareBridgeSwagger(
    "CareBridge AppointmentService API",
    "Manages provider availability schedules, time slots, and appointment lifecycle workflows.");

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
        var dbContext = services.GetRequiredService<AppointmentDbContext>();
        await dbContext.Database.MigrateAsync();

        var identityClient = services.GetRequiredService<IIdentityInternalClient>();
        var patientClient = services.GetRequiredService<IPatientInternalClient>();
        await AppointmentSeeder.SeedAsync(dbContext, identityClient, patientClient);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "An error occurred while migrating or seeding CareBridge.AppointmentService.");
    }
}

app.Run();
