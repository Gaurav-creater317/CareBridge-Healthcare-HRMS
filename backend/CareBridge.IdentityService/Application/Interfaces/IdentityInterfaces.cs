using CareBridge.IdentityService.Application.DTOs.Auth;
using CareBridge.IdentityService.Application.DTOs.Identity;
using CareBridge.IdentityService.Domain.Entities;
using CareBridge.Shared.Models;

namespace CareBridge.IdentityService.Application.Interfaces;

public interface IPasswordHasher
{
    string HashPassword(string password);
    bool VerifyPassword(string password, string passwordHash);
}

public interface IJwtTokenGenerator
{
    (string Token, DateTime ExpiresAt) GenerateToken(User user);
}

public interface IAuthService
{
    Task<LoginResponseDto> LoginAsync(LoginRequestDto request, string? ipAddress = null, CancellationToken cancellationToken = default);
    Task<CurrentUserDto> GetCurrentUserAsync(int userId, CancellationToken cancellationToken = default);
}

public interface IUserRepository
{
    Task<User?> GetByUsernameOrEmailAsync(string usernameOrEmail, CancellationToken cancellationToken = default);
    Task<User?> GetByIdWithRoleAsync(int id, CancellationToken cancellationToken = default);
    Task<List<User>> GetActiveUsersByRoleAsync(string roleName, CancellationToken cancellationToken = default);
    Task<(List<User> Items, int TotalCount)> GetPagedAsync(
        int page,
        int pageSize,
        string? search,
        string? roleName,
        bool? isActive,
        CancellationToken cancellationToken = default);
    Task<bool> ExistsByUsernameAsync(string username, int? excludeUserId = null, CancellationToken cancellationToken = default);
    Task<bool> ExistsByEmailAsync(string email, int? excludeUserId = null, CancellationToken cancellationToken = default);
    Task<int> CountActiveUsersByRoleAsync(string roleName, CancellationToken cancellationToken = default);
    Task<List<Role>> GetAllRolesAsync(CancellationToken cancellationToken = default);
    Task<Role?> GetRoleByNameAsync(string roleName, CancellationToken cancellationToken = default);
    Task AddAsync(User user, CancellationToken cancellationToken = default);
    Task UpdateAsync(User user, CancellationToken cancellationToken = default);
}

public interface IAuditLogRepository
{
    Task AddAsync(AuditLog auditLog, CancellationToken cancellationToken = default);
    Task<(List<AuditLog> Items, int TotalCount)> GetPagedAsync(
        int page,
        int pageSize,
        string? action,
        string? search,
        CancellationToken cancellationToken = default);
}

public interface IPracticeSettingRepository
{
    Task<PracticeSetting?> GetCurrentAsync(CancellationToken cancellationToken = default);
    Task<PracticeSetting> CreateAsync(PracticeSetting setting, CancellationToken cancellationToken = default);
    Task UpdateAsync(PracticeSetting setting, CancellationToken cancellationToken = default);
}

public interface IUserManagementService
{
    Task<PagedResultDto<UserSummaryDto>> GetUsersAsync(
        int page = 1,
        int pageSize = 10,
        string? search = null,
        string? role = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default);
    Task<UserSummaryDto> GetUserByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<InternalUserVerificationDto> GetInternalUserVerificationAsync(int id, CancellationToken cancellationToken = default);
    Task<InternalUserVerificationDto> GetInternalUserByUsernameAsync(string username, CancellationToken cancellationToken = default);
    Task<List<InternalUserVerificationDto>> GetInternalUsersByRoleAsync(string roleName, CancellationToken cancellationToken = default);
    Task<List<ProviderDirectoryDto>> GetActiveProvidersAsync(CancellationToken cancellationToken = default);
    Task<List<RoleOptionDto>> GetRolesAsync(CancellationToken cancellationToken = default);
    Task<UserSummaryDto> CreateUserAsync(
        CreateUserDto dto,
        int actorUserId,
        string? ipAddress = null,
        CancellationToken cancellationToken = default);
    Task<UserSummaryDto> UpdateUserAsync(
        int id,
        UpdateUserDto dto,
        int actorUserId,
        string? ipAddress = null,
        CancellationToken cancellationToken = default);
    Task<UserSummaryDto> UpdateUserStatusAsync(
        int id,
        UpdateUserStatusDto dto,
        int actorUserId,
        string? ipAddress = null,
        CancellationToken cancellationToken = default);
    Task ResetPasswordAsync(
        int id,
        ResetUserPasswordDto dto,
        int actorUserId,
        string? ipAddress = null,
        CancellationToken cancellationToken = default);
    Task<PagedResultDto<AuditLogDto>> GetAuditLogsAsync(
        int page = 1,
        int pageSize = 15,
        string? action = null,
        string? search = null,
        CancellationToken cancellationToken = default);
}

public interface IPracticeSettingsService
{
    Task<PracticeSettingDto> GetPracticeSettingsAsync(CancellationToken cancellationToken = default);
    Task<PracticeSettingDto> UpdatePracticeSettingsAsync(
        UpdatePracticeSettingDto dto,
        int actorUserId,
        string? ipAddress = null,
        CancellationToken cancellationToken = default);
}
