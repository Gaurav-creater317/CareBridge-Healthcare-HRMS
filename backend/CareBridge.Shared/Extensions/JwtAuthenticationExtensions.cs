using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace CareBridge.Shared.Extensions;

public static class JwtAuthenticationExtensions
{
    public static IServiceCollection AddCareBridgeJwtAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var configuredSecret = configuration["JwtSettings:SecretKey"];
        var secretKey = !string.IsNullOrWhiteSpace(configuredSecret)
            ? configuredSecret.Trim()
            : Environment.GetEnvironmentVariable("JWT_SECRET_KEY");

        if (string.IsNullOrWhiteSpace(secretKey) || secretKey.Length < 32)
        {
            throw new InvalidOperationException(
                "JwtSettings:SecretKey (or JWT_SECRET_KEY environment variable) must be configured with at least 32 characters.");
        }

        var issuer = configuration["JwtSettings:Issuer"] ?? "HealthcareManagementAPI";
        var audience = configuration["JwtSettings:Audience"] ?? "HealthcareManagementClient";

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = issuer,
                ValidAudience = audience,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
                ClockSkew = TimeSpan.FromMinutes(1)
            };
        });

        return services;
    }
}
