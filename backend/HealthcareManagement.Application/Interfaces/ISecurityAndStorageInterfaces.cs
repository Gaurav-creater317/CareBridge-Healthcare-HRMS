using HealthcareManagement.Application.DTOs.PreAuthorization;
using HealthcareManagement.Domain.Entities;

namespace HealthcareManagement.Application.Interfaces;

public interface IJwtTokenGenerator
{
    (string Token, DateTime ExpiresAt) GenerateToken(User user);
}

public interface IPasswordHasher
{
    string HashPassword(string password);
    bool VerifyPassword(string password, string passwordHash);
}

public interface IFileStorageService
{
    Task<string> SaveFileAsync(UploadedFileDto file, CancellationToken cancellationToken = default);
    Task<Stream> OpenReadAsync(string storedFileName, CancellationToken cancellationToken = default);
}
