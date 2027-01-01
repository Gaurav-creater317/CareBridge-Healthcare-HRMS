using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using CareBridge.IdentityService.Application.Interfaces;
using CareBridge.IdentityService.Domain.Entities;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace CareBridge.IdentityService.Infrastructure.Services;

public class JwtTokenGenerator : IJwtTokenGenerator
{
    private readonly IConfiguration _configuration;

    public JwtTokenGenerator(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public (string Token, DateTime ExpiresAt) GenerateToken(User user)
    {
        var configuredSecret = _configuration["JwtSettings:SecretKey"];
        var secretKey = !string.IsNullOrWhiteSpace(configuredSecret)
            ? configuredSecret.Trim()
            : Environment.GetEnvironmentVariable("JWT_SECRET_KEY");

        if (string.IsNullOrWhiteSpace(secretKey) || secretKey.Length < 32)
        {
            throw new InvalidOperationException(
                "JwtSettings:SecretKey (or JWT_SECRET_KEY environment variable) must be configured with at least 32 characters.");
        }

        var issuer = _configuration["JwtSettings:Issuer"] ?? "HealthcareManagementAPI";
        var audience = _configuration["JwtSettings:Audience"] ?? "HealthcareManagementClient";
        var expirationMinutes = int.TryParse(_configuration["JwtSettings:ExpirationMinutes"], out var mins) ? mins : 480;

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Username),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.GivenName, user.FullName),
            new(ClaimTypes.Role, user.Role.Name),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var expiresAt = DateTime.UtcNow.AddMinutes(expirationMinutes);

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: credentials);

        var encodedToken = new JwtSecurityTokenHandler().WriteToken(token);
        return (encodedToken, expiresAt);
    }
}
