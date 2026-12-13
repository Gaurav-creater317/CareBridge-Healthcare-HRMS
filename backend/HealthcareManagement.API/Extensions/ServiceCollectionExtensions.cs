using HealthcareManagement.Application.Interfaces;
using HealthcareManagement.Application.Services;
using HealthcareManagement.Infrastructure.Data;
using HealthcareManagement.Infrastructure.Repositories;
using HealthcareManagement.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace HealthcareManagement.API.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApplicationServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is missing.");

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(connectionString));

        // Repositories
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IPatientRepository, PatientRepository>();
        services.AddScoped<IPreAuthorizationRepository, PreAuthorizationRepository>();

        // Application Services
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IPatientService, PatientService>();
        services.AddScoped<IPreAuthorizationService, PreAuthorizationService>();

        // Infrastructure Services
        services.AddScoped<IPasswordHasher, PasswordHasherService>();
        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddScoped<IFileStorageService, LocalFileStorageService>();
        services.AddScoped<IAiDocumentExtractorService, AiDocumentExtractorService>();

        return services;
    }
}
