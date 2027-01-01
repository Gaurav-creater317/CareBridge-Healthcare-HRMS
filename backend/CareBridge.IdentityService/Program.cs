using System.Text.Json.Serialization;
using CareBridge.IdentityService.Application.Interfaces;
using CareBridge.IdentityService.Extensions;
using CareBridge.IdentityService.Infrastructure.Data;
using CareBridge.Shared.Extensions;
using CareBridge.Shared.Middleware;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddIdentityServiceDependencies(builder.Configuration);
builder.Services.AddCareBridgeJwtAuthentication(builder.Configuration);
builder.Services.AddAuthorization();
builder.Services.AddCareBridgeSwagger(
    "CareBridge IdentityService API",
    "Manages 6-role JWT Authentication, Admin User Management, Practice Settings, and Audit Logs.");

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? ["http://localhost:5000", "http://localhost:5173"];

builder.Services.AddCors(options =>
{
    options.AddPolicy("IdentityPolicy", policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod();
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

app.UseCors("IdentityPolicy");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();
    try
    {
        var dbContext = services.GetRequiredService<IdentityDbContext>();
        var passwordHasher = services.GetRequiredService<IPasswordHasher>();
        await IdentitySeeder.SeedAsync(dbContext, passwordHasher);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "An error occurred while seeding CareBridge.IdentityService.");
    }
}

app.Run();
