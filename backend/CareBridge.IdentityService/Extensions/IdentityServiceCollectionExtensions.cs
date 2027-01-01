using CareBridge.IdentityService.Application.Interfaces;
using CareBridge.IdentityService.Application.Services;
using CareBridge.IdentityService.Infrastructure.Data;
using CareBridge.IdentityService.Infrastructure.Repositories;
using CareBridge.IdentityService.Infrastructure.Services;
using CareBridge.Shared.Security;
using Microsoft.EntityFrameworkCore;

namespace CareBridge.IdentityService.Extensions;

public static class IdentityServiceCollectionExtensions
{
    public static IServiceCollection AddIdentityServiceDependencies(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is missing.");

        services.AddDbContext<IdentityDbContext>(options =>
            options.UseSqlServer(connectionString));

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();
        services.AddScoped<IPracticeSettingRepository, PracticeSettingRepository>();

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserManagementService, UserManagementService>();
        services.AddScoped<IPracticeSettingsService, PracticeSettingsService>();

        services.AddScoped<IPasswordHasher, PasswordHasherService>();
        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddScoped<InternalServiceAuthFilter>();

        return services;
    }
}
