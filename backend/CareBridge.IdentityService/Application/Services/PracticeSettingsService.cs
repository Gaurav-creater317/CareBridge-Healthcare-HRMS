using CareBridge.IdentityService.Application.DTOs.Identity;
using CareBridge.IdentityService.Application.Interfaces;
using CareBridge.IdentityService.Domain.Entities;

namespace CareBridge.IdentityService.Application.Services;

public class PracticeSettingsService : IPracticeSettingsService
{
    private readonly IPracticeSettingRepository _settingRepository;
    private readonly IUserRepository _userRepository;
    private readonly IAuditLogRepository _auditLogRepository;

    public PracticeSettingsService(
        IPracticeSettingRepository settingRepository,
        IUserRepository userRepository,
        IAuditLogRepository auditLogRepository)
    {
        _settingRepository = settingRepository;
        _userRepository = userRepository;
        _auditLogRepository = auditLogRepository;
    }

    public async Task<PracticeSettingDto> GetPracticeSettingsAsync(CancellationToken cancellationToken = default)
    {
        var setting = await EnsureCurrentSettingAsync(cancellationToken);
        return MapToDto(setting);
    }

    public async Task<PracticeSettingDto> UpdatePracticeSettingsAsync(
        UpdatePracticeSettingDto dto,
        int actorUserId,
        string? ipAddress = null,
        CancellationToken cancellationToken = default)
    {
        var setting = await EnsureCurrentSettingAsync(cancellationToken);

        setting.PracticeName = dto.PracticeName.Trim();
        setting.Specialty = dto.Specialty.Trim();
        setting.Phone = string.IsNullOrWhiteSpace(dto.Phone) ? null : dto.Phone.Trim();
        setting.Email = string.IsNullOrWhiteSpace(dto.Email) ? null : dto.Email.Trim().ToLowerInvariant();
        setting.Address = string.IsNullOrWhiteSpace(dto.Address) ? null : dto.Address.Trim();
        setting.City = string.IsNullOrWhiteSpace(dto.City) ? null : dto.City.Trim();
        setting.State = string.IsNullOrWhiteSpace(dto.State) ? null : dto.State.Trim();
        setting.PostalCode = string.IsNullOrWhiteSpace(dto.PostalCode) ? null : dto.PostalCode.Trim();
        setting.Country = dto.Country.Trim();
        setting.TimeZone = dto.TimeZone.Trim();
        setting.ClinicalInteropStatus = dto.ClinicalInteropStatus.Trim();
        setting.ClearinghouseStatus = dto.ClearinghouseStatus.Trim();
        setting.IsActive = dto.IsActive;

        await _settingRepository.UpdateAsync(setting, cancellationToken);

        var actor = await _userRepository.GetByIdWithRoleAsync(actorUserId, cancellationToken);
        await _auditLogRepository.AddAsync(
            new AuditLog
            {
                ActorUserId = actorUserId,
                ActorUsername = actor?.Username,
                ActorRole = actor?.Role.Name,
                Action = "PracticeSettingsUpdated",
                EntityType = "PracticeSetting",
                EntityId = setting.Id.ToString(),
                Details = $"Updated practice profile '{setting.PracticeName}' ({setting.TimeZone}).",
                IpAddress = ipAddress
            },
            cancellationToken);

        return MapToDto(setting);
    }

    private async Task<PracticeSetting> EnsureCurrentSettingAsync(CancellationToken cancellationToken)
    {
        var existing = await _settingRepository.GetCurrentAsync(cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        return await _settingRepository.CreateAsync(new PracticeSetting(), cancellationToken);
    }

    private static PracticeSettingDto MapToDto(PracticeSetting setting)
    {
        return new PracticeSettingDto
        {
            Id = setting.Id,
            PracticeName = setting.PracticeName,
            Specialty = setting.Specialty,
            Phone = setting.Phone,
            Email = setting.Email,
            Address = setting.Address,
            City = setting.City,
            State = setting.State,
            PostalCode = setting.PostalCode,
            Country = setting.Country,
            TimeZone = setting.TimeZone,
            ClinicalInteropStatus = setting.ClinicalInteropStatus,
            ClearinghouseStatus = setting.ClearinghouseStatus,
            IsActive = setting.IsActive,
            UpdatedAt = setting.UpdatedAt
        };
    }
}
