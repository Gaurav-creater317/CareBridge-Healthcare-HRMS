using CareBridge.IdentityService.Application.DTOs.Identity;
using CareBridge.Shared.Models;
using CareBridge.Shared.Exceptions;
using CareBridge.IdentityService.Application.Interfaces;
using CareBridge.IdentityService.Application.Validators;
using CareBridge.IdentityService.Domain.Entities;
using CareBridge.IdentityService.Domain.Enums;

namespace CareBridge.IdentityService.Application.Services;

public class UserManagementService : IUserManagementService
{
    private readonly IUserRepository _userRepository;
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly IPasswordHasher _passwordHasher;

    public UserManagementService(
        IUserRepository userRepository,
        IAuditLogRepository auditLogRepository,
        IPasswordHasher passwordHasher)
    {
        _userRepository = userRepository;
        _auditLogRepository = auditLogRepository;
        _passwordHasher = passwordHasher;
    }

    public async Task<PagedResultDto<UserSummaryDto>> GetUsersAsync(
        int page = 1,
        int pageSize = 10,
        string? search = null,
        string? role = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var safePage = Math.Max(1, page);
        var safePageSize = Math.Clamp(pageSize, 1, 50);

        string? validatedRole = null;
        if (!string.IsNullOrWhiteSpace(role))
        {
            if (!Enum.TryParse<UserRole>(role.Trim(), ignoreCase: true, out var parsedRole) ||
                !Enum.IsDefined(typeof(UserRole), parsedRole))
            {
                throw new ValidationException("Invalid role filter.");
            }
            validatedRole = parsedRole.ToString();
        }

        var (items, totalCount) = await _userRepository.GetPagedAsync(
            safePage,
            safePageSize,
            search?.Trim(),
            validatedRole,
            isActive,
            cancellationToken);

        return new PagedResultDto<UserSummaryDto>
        {
            Items = items.Select(MapToSummary).ToList(),
            TotalCount = totalCount,
            Page = safePage,
            PageSize = safePageSize
        };
    }

    public async Task<UserSummaryDto> GetUserByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdWithRoleAsync(id, cancellationToken)
            ?? throw new NotFoundException($"User with ID {id} was not found.");

        return MapToSummary(user);
    }

    public async Task<InternalUserVerificationDto> GetInternalUserVerificationAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdWithRoleAsync(id, cancellationToken)
            ?? throw new NotFoundException($"User with ID {id} was not found.");

        return new InternalUserVerificationDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Username = user.Username,
            Role = user.Role.Name,
            IsActive = user.IsActive
        };
    }

    public async Task<InternalUserVerificationDto> GetInternalUserByUsernameAsync(
        string username,
        CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByUsernameOrEmailAsync(username, cancellationToken)
            ?? throw new NotFoundException($"User '{username}' was not found.");

        return new InternalUserVerificationDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Username = user.Username,
            Role = user.Role.Name,
            IsActive = user.IsActive
        };
    }

    public async Task<List<InternalUserVerificationDto>> GetInternalUsersByRoleAsync(
        string roleName,
        CancellationToken cancellationToken = default)
    {
        var users = await _userRepository.GetActiveUsersByRoleAsync(roleName.Trim(), cancellationToken);
        return users.Select(u => new InternalUserVerificationDto
        {
            Id = u.Id,
            FullName = u.FullName,
            Username = u.Username,
            Role = u.Role.Name,
            IsActive = u.IsActive
        }).ToList();
    }

    public async Task<List<ProviderDirectoryDto>> GetActiveProvidersAsync(CancellationToken cancellationToken = default)
    {
        var doctors = await _userRepository.GetActiveUsersByRoleAsync(UserRole.Doctor.ToString(), cancellationToken);
        return doctors.Select(u => new ProviderDirectoryDto
        {
            Id = u.Id,
            FullName = u.FullName,
            Role = u.Role.Name
        }).ToList();
    }

    public async Task<List<RoleOptionDto>> GetRolesAsync(CancellationToken cancellationToken = default)
    {
        var roles = await _userRepository.GetAllRolesAsync(cancellationToken);
        return roles.Select(r => new RoleOptionDto
        {
            Id = r.Id,
            Name = r.Name,
            Description = r.Description
        }).ToList();
    }

    public async Task<UserSummaryDto> CreateUserAsync(
        CreateUserDto dto,
        int actorUserId,
        string? ipAddress = null,
        CancellationToken cancellationToken = default)
    {
        UserValidator.ValidateCreate(dto);

        var normalizedUsername = dto.Username.Trim().ToLowerInvariant();
        var normalizedEmail = dto.Email.Trim().ToLowerInvariant();

        if (await _userRepository.ExistsByUsernameAsync(normalizedUsername, null, cancellationToken))
        {
            throw new ConflictException($"Username '{normalizedUsername}' is already taken.");
        }

        if (await _userRepository.ExistsByEmailAsync(normalizedEmail, null, cancellationToken))
        {
            throw new ConflictException($"Email '{normalizedEmail}' is already registered.");
        }

        var roleEntity = await _userRepository.GetRoleByNameAsync(dto.Role.ToString(), cancellationToken)
            ?? throw new ValidationException($"Role '{dto.Role}' is not configured in the database.");

        var user = new User
        {
            FullName = dto.FullName.Trim(),
            Username = normalizedUsername,
            Email = normalizedEmail,
            PasswordHash = _passwordHasher.HashPassword(dto.Password),
            RoleId = roleEntity.Id,
            IsActive = dto.IsActive
        };

        await _userRepository.AddAsync(user, cancellationToken);

        var created = await _userRepository.GetByIdWithRoleAsync(user.Id, cancellationToken)
            ?? throw new InvalidOperationException("Failed to reload created user.");

        await RecordActorAuditAsync(
            actorUserId,
            "UserCreated",
            "User",
            created.Id.ToString(),
            $"Created user '{created.Username}' with role '{created.Role.Name}' (Active: {created.IsActive}).",
            ipAddress,
            cancellationToken);

        return MapToSummary(created);
    }

    public async Task<UserSummaryDto> UpdateUserAsync(
        int id,
        UpdateUserDto dto,
        int actorUserId,
        string? ipAddress = null,
        CancellationToken cancellationToken = default)
    {
        UserValidator.ValidateUpdate(dto);

        var existing = await _userRepository.GetByIdWithRoleAsync(id, cancellationToken)
            ?? throw new NotFoundException($"User with ID {id} was not found.");

        var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
        if (await _userRepository.ExistsByEmailAsync(normalizedEmail, id, cancellationToken))
        {
            throw new ConflictException($"Email '{normalizedEmail}' is already used by another account.");
        }

        var targetRoleName = dto.Role.ToString();
        var roleEntity = await _userRepository.GetRoleByNameAsync(targetRoleName, cancellationToken)
            ?? throw new ValidationException($"Role '{targetRoleName}' is not configured in the database.");

        var wasActiveAdmin = existing.IsActive &&
            existing.Role.Name.Equals(UserRole.Admin.ToString(), StringComparison.OrdinalIgnoreCase);
        var remainsActiveAdmin = dto.IsActive && dto.Role == UserRole.Admin;

        if (wasActiveAdmin && !remainsActiveAdmin)
        {
            await EnsureNotLastActiveAdminAsync(cancellationToken);
        }

        var previousRole = existing.Role.Name;
        var previousActive = existing.IsActive;

        existing.FullName = dto.FullName.Trim();
        existing.Email = normalizedEmail;
        existing.RoleId = roleEntity.Id;
        existing.Role = roleEntity;
        existing.IsActive = dto.IsActive;

        await _userRepository.UpdateAsync(existing, cancellationToken);

        var actionName = !previousRole.Equals(targetRoleName, StringComparison.OrdinalIgnoreCase)
            ? "UserRoleAssigned"
            : "UserUpdated";

        await RecordActorAuditAsync(
            actorUserId,
            actionName,
            "User",
            existing.Id.ToString(),
            $"Updated user '{existing.Username}': Role {previousRole} -> {targetRoleName}, Active {previousActive} -> {existing.IsActive}.",
            ipAddress,
            cancellationToken);

        return MapToSummary(existing);
    }

    public async Task<UserSummaryDto> UpdateUserStatusAsync(
        int id,
        UpdateUserStatusDto dto,
        int actorUserId,
        string? ipAddress = null,
        CancellationToken cancellationToken = default)
    {
        var existing = await _userRepository.GetByIdWithRoleAsync(id, cancellationToken)
            ?? throw new NotFoundException($"User with ID {id} was not found.");

        if (!dto.IsActive && existing.IsActive &&
            existing.Role.Name.Equals(UserRole.Admin.ToString(), StringComparison.OrdinalIgnoreCase))
        {
            await EnsureNotLastActiveAdminAsync(cancellationToken);
        }

        existing.IsActive = dto.IsActive;
        await _userRepository.UpdateAsync(existing, cancellationToken);

        await RecordActorAuditAsync(
            actorUserId,
            "UserStatusChanged",
            "User",
            existing.Id.ToString(),
            $"Set user '{existing.Username}' active status to {existing.IsActive}.",
            ipAddress,
            cancellationToken);

        return MapToSummary(existing);
    }

    public async Task ResetPasswordAsync(
        int id,
        ResetUserPasswordDto dto,
        int actorUserId,
        string? ipAddress = null,
        CancellationToken cancellationToken = default)
    {
        UserValidator.ValidateResetPassword(dto);

        var existing = await _userRepository.GetByIdWithRoleAsync(id, cancellationToken)
            ?? throw new NotFoundException($"User with ID {id} was not found.");

        existing.PasswordHash = _passwordHasher.HashPassword(dto.NewPassword);
        await _userRepository.UpdateAsync(existing, cancellationToken);

        await RecordActorAuditAsync(
            actorUserId,
            "UserPasswordReset",
            "User",
            existing.Id.ToString(),
            $"Password reset by Admin for user '{existing.Username}'.",
            ipAddress,
            cancellationToken);
    }

    public async Task<PagedResultDto<AuditLogDto>> GetAuditLogsAsync(
        int page = 1,
        int pageSize = 15,
        string? action = null,
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        var safePage = Math.Max(1, page);
        var safePageSize = Math.Clamp(pageSize, 1, 50);

        var (items, totalCount) = await _auditLogRepository.GetPagedAsync(
            safePage,
            safePageSize,
            action?.Trim(),
            search?.Trim(),
            cancellationToken);

        return new PagedResultDto<AuditLogDto>
        {
            Items = items.Select(a => new AuditLogDto
            {
                Id = a.Id,
                ActorUserId = a.ActorUserId,
                ActorUsername = a.ActorUsername,
                ActorRole = a.ActorRole,
                Action = a.Action,
                EntityType = a.EntityType,
                EntityId = a.EntityId,
                Details = a.Details,
                IpAddress = a.IpAddress,
                CreatedAt = a.CreatedAt
            }).ToList(),
            TotalCount = totalCount,
            Page = safePage,
            PageSize = safePageSize
        };
    }

    private async Task EnsureNotLastActiveAdminAsync(CancellationToken cancellationToken)
    {
        var activeAdmins = await _userRepository.CountActiveUsersByRoleAsync(
            UserRole.Admin.ToString(),
            cancellationToken);

        if (activeAdmins <= 1)
        {
            throw new ConflictException("Cannot deactivate or reassign the last active Admin account.");
        }
    }

    private async Task RecordActorAuditAsync(
        int actorUserId,
        string action,
        string entityType,
        string? entityId,
        string details,
        string? ipAddress,
        CancellationToken cancellationToken)
    {
        var actor = await _userRepository.GetByIdWithRoleAsync(actorUserId, cancellationToken);

        await _auditLogRepository.AddAsync(
            new AuditLog
            {
                ActorUserId = actorUserId,
                ActorUsername = actor?.Username,
                ActorRole = actor?.Role.Name,
                Action = action,
                EntityType = entityType,
                EntityId = entityId,
                Details = details,
                IpAddress = ipAddress
            },
            cancellationToken);
    }

    private static UserSummaryDto MapToSummary(User user)
    {
        return new UserSummaryDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Username = user.Username,
            Email = user.Email,
            RoleId = user.RoleId,
            Role = user.Role.Name,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt
        };
    }
}
