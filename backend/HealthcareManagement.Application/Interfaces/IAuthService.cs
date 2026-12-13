using HealthcareManagement.Application.DTOs.Auth;

namespace HealthcareManagement.Application.Interfaces;

public interface IAuthService
{
    Task<LoginResponseDto> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default);
    Task<CurrentUserDto> GetCurrentUserAsync(int userId, CancellationToken cancellationToken = default);
}
