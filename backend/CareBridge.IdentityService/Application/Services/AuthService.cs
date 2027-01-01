using CareBridge.IdentityService.Application.DTOs.Auth;
using CareBridge.Shared.Exceptions;
using CareBridge.IdentityService.Application.Interfaces;
using CareBridge.IdentityService.Domain.Entities;

namespace CareBridge.IdentityService.Application.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;

    public AuthService(
        IUserRepository userRepository,
        IAuditLogRepository auditLogRepository,
        IPasswordHasher passwordHasher,
        IJwtTokenGenerator jwtTokenGenerator)
    {
        _userRepository = userRepository;
        _auditLogRepository = auditLogRepository;
        _passwordHasher = passwordHasher;
        _jwtTokenGenerator = jwtTokenGenerator;
    }

    public async Task<LoginResponseDto> LoginAsync(
        LoginRequestDto request,
        string? ipAddress = null,
        CancellationToken cancellationToken = default)
    {
        var identifier = request.UsernameOrEmail.Trim();
        var user = await _userRepository.GetByUsernameOrEmailAsync(identifier, cancellationToken);

        if (user is null || !user.IsActive)
        {
            await WriteAuditAsync(
                user?.Id,
                user?.Username ?? identifier,
                user?.Role?.Name,
                "LoginFailed",
                user is null ? "User not found." : "Account is inactive.",
                ipAddress,
                cancellationToken);

            throw new UnauthorizedException("Invalid username/email or password.");
        }

        if (!_passwordHasher.VerifyPassword(request.Password, user.PasswordHash))
        {
            await WriteAuditAsync(
                user.Id,
                user.Username,
                user.Role.Name,
                "LoginFailed",
                "Incorrect password.",
                ipAddress,
                cancellationToken);

            throw new UnauthorizedException("Invalid username/email or password.");
        }

        var (token, expiresAt) = _jwtTokenGenerator.GenerateToken(user);

        await WriteAuditAsync(
            user.Id,
            user.Username,
            user.Role.Name,
            "LoginSuccess",
            $"Authenticated role '{user.Role.Name}'.",
            ipAddress,
            cancellationToken);

        return new LoginResponseDto
        {
            Token = token,
            ExpiresAt = expiresAt,
            User = new CurrentUserDto
            {
                Id = user.Id,
                FullName = user.FullName,
                Username = user.Username,
                Email = user.Email,
                Role = user.Role.Name
            }
        };
    }

    public async Task<CurrentUserDto> GetCurrentUserAsync(int userId, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdWithRoleAsync(userId, cancellationToken);
        if (user is null || !user.IsActive)
        {
            throw new NotFoundException("Authenticated user not found.");
        }

        return new CurrentUserDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Username = user.Username,
            Email = user.Email,
            Role = user.Role.Name
        };
    }

    private async Task WriteAuditAsync(
        int? actorUserId,
        string? actorUsername,
        string? actorRole,
        string action,
        string details,
        string? ipAddress,
        CancellationToken cancellationToken)
    {
        await _auditLogRepository.AddAsync(
            new AuditLog
            {
                ActorUserId = actorUserId,
                ActorUsername = actorUsername,
                ActorRole = actorRole,
                Action = action,
                EntityType = "Auth",
                EntityId = actorUserId?.ToString(),
                Details = details,
                IpAddress = ipAddress
            },
            cancellationToken);
    }
}
