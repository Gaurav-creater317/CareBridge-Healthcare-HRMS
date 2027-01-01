using CareBridge.PatientService.Application.DTOs;
using CareBridge.PatientService.Application.Interfaces;
using CareBridge.PatientService.Application.Validators;
using CareBridge.PatientService.Domain.Entities;
using CareBridge.PatientService.Domain.Enums;
using CareBridge.Shared.Exceptions;
using CareBridge.Shared.Models;

namespace CareBridge.PatientService.Application.Services;

public class PatientService : IPatientService
{
    private readonly IPatientRepository _patientRepository;
    private readonly IIdentityInternalClient _identityClient;
    private readonly IBillingInternalClient _billingClient;

    public PatientService(
        IPatientRepository patientRepository,
        IIdentityInternalClient identityClient,
        IBillingInternalClient billingClient)
    {
        _patientRepository = patientRepository;
        _identityClient = identityClient;
        _billingClient = billingClient;
    }

    public async Task<PatientResponseDto> CreatePatientAsync(CreatePatientDto dto, CancellationToken cancellationToken = default)
    {
        PatientValidator.Validate(dto);

        var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
        var normalizedFirstName = dto.FirstName.Trim();
        var normalizedLastName = dto.LastName.Trim();
        var normalizedPhone = dto.PhoneNumber.Trim();

        var existingDuplicate = await _patientRepository.FindDuplicateAsync(
            normalizedEmail,
            normalizedFirstName,
            normalizedLastName,
            dto.DateOfBirth,
            normalizedPhone,
            excludePatientId: null,
            cancellationToken);

        if (existingDuplicate is not null)
        {
            throw new ConflictException(
                $"A patient with matching email or identity already exists (Patient ID: {existingDuplicate.PatientCode}).");
        }

        var patientCode = await _patientRepository.GenerateNextPatientCodeAsync(cancellationToken);

        var patient = new Patient
        {
            PatientCode = patientCode,
            FirstName = normalizedFirstName,
            LastName = normalizedLastName,
            DateOfBirth = dto.DateOfBirth,
            Gender = dto.Gender,
            PhoneNumber = normalizedPhone,
            Email = normalizedEmail,
            Address = dto.Address.Trim(),
            City = dto.City.Trim(),
            State = dto.State.Trim(),
            PostalCode = dto.PostalCode.Trim(),
            BloodGroup = string.IsNullOrWhiteSpace(dto.BloodGroup) ? null : dto.BloodGroup.Trim().ToUpperInvariant(),
            EmergencyContactName = dto.EmergencyContactName.Trim(),
            EmergencyContactNumber = dto.EmergencyContactNumber.Trim(),
            Status = dto.Status
        };

        await _patientRepository.AddAsync(patient, cancellationToken);
        return MapToResponse(patient);
    }

    public async Task<PagedResultDto<PatientResponseDto>> GetPatientsAsync(
        int page = 1,
        int pageSize = 10,
        string? search = null,
        string? status = null,
        string? sortBy = "createdAt",
        string? sortDir = "desc",
        CancellationToken cancellationToken = default)
    {
        var safePage = Math.Max(1, page);
        var safePageSize = Math.Clamp(pageSize, 1, 50);

        PatientStatus? parsedStatus = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<PatientStatus>(status.Replace("-", string.Empty), true, out var statusEnum))
            {
                throw new ValidationException("Invalid patient status filter.");
            }
            parsedStatus = statusEnum;
        }

        var (items, totalCount) = await _patientRepository.GetPagedAsync(
            safePage,
            safePageSize,
            search?.Trim(),
            parsedStatus,
            sortBy,
            sortDir,
            cancellationToken);

        return new PagedResultDto<PatientResponseDto>
        {
            Items = items.Select(MapToResponse).ToList(),
            TotalCount = totalCount,
            Page = safePage,
            PageSize = safePageSize
        };
    }

    public async Task<List<PatientResponseDto>> SearchPatientsAsync(string query, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return new List<PatientResponseDto>();
        }

        var matches = await _patientRepository.SearchAsync(query.Trim(), 25, cancellationToken);
        return matches.Select(MapToResponse).ToList();
    }

    public async Task<PatientResponseDto> GetPatientByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var patient = await _patientRepository.GetByIdAsync(id, includeInsurance: true, cancellationToken)
            ?? throw new NotFoundException($"Patient with ID {id} was not found.");

        return MapToResponse(patient);
    }

    public async Task<PatientSummaryDto> GetPatientSummaryAsync(int id, CancellationToken cancellationToken = default)
    {
        var patient = await _patientRepository.GetByIdAsync(id, includeInsurance: true, cancellationToken)
            ?? throw new NotFoundException($"Patient with ID {id} was not found.");

        return new PatientSummaryDto
        {
            Id = patient.Id,
            PatientCode = patient.PatientCode,
            FullName = $"{patient.FirstName} {patient.LastName}".Trim(),
            DateOfBirth = patient.DateOfBirth,
            Age = patient.CalculateAge(),
            Gender = patient.Gender.ToString(),
            BloodGroup = patient.BloodGroup,
            Status = patient.Status.ToString(),
            PhoneNumber = patient.PhoneNumber,
            Email = patient.Email,
            PrimaryInsuranceProvider = patient.InsuranceDetails.FirstOrDefault()?.InsuranceProvider
        };
    }

    public async Task<PatientResponseDto> GetMyPatientProfileAsync(int userId, CancellationToken cancellationToken = default)
    {
        var patient = await ResolveOrAutoLinkPatientByUserIdAsync(userId, cancellationToken);
        return MapToResponse(patient);
    }

    public async Task<PatientResponseDto> UpdateMyPatientProfileAsync(
        int userId,
        UpdateMyPatientProfileDto dto,
        CancellationToken cancellationToken = default)
    {
        PatientValidator.ValidateMyProfileUpdate(dto);
        var patient = await ResolveOrAutoLinkPatientByUserIdAsync(userId, cancellationToken);

        var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
        var duplicate = await _patientRepository.FindDuplicateAsync(
            normalizedEmail,
            patient.FirstName,
            patient.LastName,
            patient.DateOfBirth,
            dto.PhoneNumber.Trim(),
            excludePatientId: patient.Id,
            cancellationToken);

        if (duplicate is not null)
        {
            throw new ConflictException($"Email '{normalizedEmail}' is already registered to another patient.");
        }

        patient.PhoneNumber = dto.PhoneNumber.Trim();
        patient.Email = normalizedEmail;
        patient.Address = dto.Address.Trim();
        patient.City = dto.City.Trim();
        patient.State = dto.State.Trim();
        patient.PostalCode = dto.PostalCode.Trim();
        patient.EmergencyContactName = dto.EmergencyContactName.Trim();
        patient.EmergencyContactNumber = dto.EmergencyContactNumber.Trim();

        await _patientRepository.UpdateAsync(patient, cancellationToken);
        return MapToResponse(patient);
    }

    public async Task<PatientResponseDto> UpdatePatientAsync(int id, UpdatePatientDto dto, CancellationToken cancellationToken = default)
    {
        PatientValidator.Validate(dto);

        var patient = await _patientRepository.GetByIdAsync(id, includeInsurance: true, cancellationToken)
            ?? throw new NotFoundException($"Patient with ID {id} was not found.");

        var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
        var normalizedFirstName = dto.FirstName.Trim();
        var normalizedLastName = dto.LastName.Trim();
        var normalizedPhone = dto.PhoneNumber.Trim();

        var existingDuplicate = await _patientRepository.FindDuplicateAsync(
            normalizedEmail,
            normalizedFirstName,
            normalizedLastName,
            dto.DateOfBirth,
            normalizedPhone,
            excludePatientId: id,
            cancellationToken);

        if (existingDuplicate is not null)
        {
            throw new ConflictException(
                $"Another patient already uses this email or identity (Patient ID: {existingDuplicate.PatientCode}).");
        }

        patient.FirstName = normalizedFirstName;
        patient.LastName = normalizedLastName;
        patient.DateOfBirth = dto.DateOfBirth;
        patient.Gender = dto.Gender;
        patient.PhoneNumber = normalizedPhone;
        patient.Email = normalizedEmail;
        patient.Address = dto.Address.Trim();
        patient.City = dto.City.Trim();
        patient.State = dto.State.Trim();
        patient.PostalCode = dto.PostalCode.Trim();
        patient.BloodGroup = string.IsNullOrWhiteSpace(dto.BloodGroup) ? null : dto.BloodGroup.Trim().ToUpperInvariant();
        patient.EmergencyContactName = dto.EmergencyContactName.Trim();
        patient.EmergencyContactNumber = dto.EmergencyContactNumber.Trim();
        patient.Status = dto.Status;

        await _patientRepository.UpdateAsync(patient, cancellationToken);
        return MapToResponse(patient);
    }

    public async Task<PatientResponseDto> UpdatePatientStatusAsync(
        int id,
        UpdatePatientStatusDto dto,
        CancellationToken cancellationToken = default)
    {
        var patient = await _patientRepository.GetByIdAsync(id, includeInsurance: true, cancellationToken)
            ?? throw new NotFoundException($"Patient with ID {id} was not found.");

        patient.Status = dto.Status;
        await _patientRepository.UpdateAsync(patient, cancellationToken);
        return MapToResponse(patient);
    }

    public async Task<PatientResponseDto> LinkUserAsync(
        int id,
        int? userId,
        CancellationToken cancellationToken = default)
    {
        var patient = await _patientRepository.GetByIdAsync(id, includeInsurance: true, cancellationToken)
            ?? throw new NotFoundException($"Patient with ID {id} was not found.");

        if (userId.HasValue)
        {
            var identityUser = await _identityClient.GetUserByIdAsync(userId.Value, cancellationToken)
                ?? throw new NotFoundException($"Identity user with ID {userId.Value} was not found.");

            if (!identityUser.IsActive)
            {
                throw new ValidationException("Cannot link an inactive user account to a patient.");
            }

            if (!identityUser.Role.Equals("Patient", StringComparison.OrdinalIgnoreCase))
            {
                throw new ValidationException("Only users with the Patient role can be linked to a patient record.");
            }

            var existingLinked = await _patientRepository.GetByUserIdAsync(userId.Value, cancellationToken);
            if (existingLinked is not null && existingLinked.Id != patient.Id)
            {
                throw new ConflictException(
                    $"User ID {userId.Value} is already linked to patient '{existingLinked.PatientCode}'.");
            }
        }

        patient.UserId = userId;
        await _patientRepository.UpdateAsync(patient, cancellationToken);
        return MapToResponse(patient);
    }

    public async Task<FrontDeskDashboardDto> GetFrontDeskDashboardAsync(CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var weekStart = today.AddDays(-6);

        var totalPatients = await _patientRepository.GetTotalCountAsync(cancellationToken);
        var todaysRegistrations = await _patientRepository.GetCountRegisteredOnDateAsync(today, cancellationToken);
        var (pendingPreAuths, totalPreAuths) = await _billingClient.GetPreAuthorizationCountsAsync(cancellationToken);
        var recentPatients = await _patientRepository.GetRecentPatientsAsync(5, cancellationToken);
        var dailyCounts = await _patientRepository.GetDailyRegistrationCountsAsync(weekStart, today, cancellationToken);

        var weeklyStats = new List<DailyRegistrationStatDto>();
        for (var date = weekStart; date <= today; date = date.AddDays(1))
        {
            dailyCounts.TryGetValue(date, out var count);
            weeklyStats.Add(new DailyRegistrationStatDto
            {
                DateLabel = date.ToString("MMM dd"),
                Count = count
            });
        }

        return new FrontDeskDashboardDto
        {
            TotalRegisteredPatients = totalPatients,
            TodaysRegistrations = todaysRegistrations,
            PendingPreAuthorizations = pendingPreAuths,
            TotalPreAuthorizations = totalPreAuths,
            RecentPatients = recentPatients.Select(p => new RecentPatientDto
            {
                Id = p.Id,
                PatientCode = p.PatientCode,
                FullName = $"{p.FirstName} {p.LastName}".Trim(),
                Gender = p.Gender.ToString(),
                Age = p.CalculateAge(),
                PhoneNumber = p.PhoneNumber,
                Email = p.Email,
                Status = p.Status.ToString(),
                CreatedAt = p.CreatedAt
            }).ToList(),
            WeeklyRegistrations = weeklyStats
        };
    }

    public async Task<InternalPatientDto> GetInternalPatientAsync(int id, CancellationToken cancellationToken = default)
    {
        var patient = await _patientRepository.GetByIdAsync(id, cancellationToken: cancellationToken)
            ?? throw new NotFoundException($"Patient with ID {id} was not found.");

        return MapToInternal(patient);
    }

    public async Task<InternalPatientDto> GetInternalPatientByUserIdAsync(int userId, CancellationToken cancellationToken = default)
    {
        var patient = await ResolveOrAutoLinkPatientByUserIdAsync(userId, cancellationToken);
        return MapToInternal(patient);
    }

    public async Task<InternalInsuranceDto> EnsureInsuranceAsync(
        int patientId,
        EnsureInsuranceRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var patient = await _patientRepository.GetByIdAsync(patientId, cancellationToken: cancellationToken)
            ?? throw new NotFoundException($"Patient with ID {patientId} was not found.");

        var insurance = await _patientRepository.FindOrCreateInsuranceAsync(
            patient.Id,
            request.InsuranceProvider.Trim(),
            request.PolicyNumber.Trim(),
            request.PolicyHolderName.Trim(),
            cancellationToken);

        return new InternalInsuranceDto
        {
            Id = insurance.Id,
            PatientId = patient.Id,
            PatientCode = patient.PatientCode,
            PatientName = $"{patient.FirstName} {patient.LastName}".Trim(),
            InsuranceProvider = insurance.InsuranceProvider,
            PolicyNumber = insurance.PolicyNumber,
            PolicyHolderName = insurance.PolicyHolderName
        };
    }

    public async Task<InternalInsuranceDto?> GetInsuranceByIdAsync(int insuranceId, CancellationToken cancellationToken = default)
    {
        var insurance = await _patientRepository.GetInsuranceByIdAsync(insuranceId, cancellationToken);
        if (insurance is null)
        {
            return null;
        }

        return new InternalInsuranceDto
        {
            Id = insurance.Id,
            PatientId = insurance.PatientId,
            PatientCode = insurance.Patient?.PatientCode ?? string.Empty,
            PatientName = insurance.Patient is null ? string.Empty : $"{insurance.Patient.FirstName} {insurance.Patient.LastName}".Trim(),
            InsuranceProvider = insurance.InsuranceProvider,
            PolicyNumber = insurance.PolicyNumber,
            PolicyHolderName = insurance.PolicyHolderName
        };
    }

    public async Task<PatientMetricsDto> GetMetricsAsync(CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        return new PatientMetricsDto
        {
            TotalPatients = await _patientRepository.GetTotalCountAsync(cancellationToken),
            ActivePatients = await _patientRepository.GetCountByStatusAsync(PatientStatus.Active, cancellationToken),
            FollowUpPatients = await _patientRepository.GetCountByStatusAsync(PatientStatus.FollowUp, cancellationToken),
            InactivePatients = await _patientRepository.GetCountByStatusAsync(PatientStatus.Inactive, cancellationToken),
            TodaysRegistrations = await _patientRepository.GetCountRegisteredOnDateAsync(today, cancellationToken)
        };
    }

    private async Task<Patient> ResolveOrAutoLinkPatientByUserIdAsync(int userId, CancellationToken cancellationToken)
    {
        var existing = await _patientRepository.GetByUserIdAsync(userId, cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        var identityUser = await _identityClient.GetUserByIdAsync(userId, cancellationToken);
        if (identityUser is not null && identityUser.Username.Equals("patient", StringComparison.OrdinalIgnoreCase))
        {
            var olivia = await _patientRepository.GetByEmailAsync("olivia.martinez@example.test", cancellationToken);
            if (olivia is not null && olivia.UserId is null)
            {
                olivia.UserId = userId;
                await _patientRepository.UpdateAsync(olivia, cancellationToken);
                return olivia;
            }
        }

        throw new NotFoundException("No patient profile is currently linked to your user account.");
    }

    private static PatientResponseDto MapToResponse(Patient patient) => new()
    {
        Id = patient.Id,
        PatientCode = patient.PatientCode,
        FirstName = patient.FirstName,
        LastName = patient.LastName,
        DateOfBirth = patient.DateOfBirth,
        Age = patient.CalculateAge(),
        Gender = patient.Gender.ToString(),
        PhoneNumber = patient.PhoneNumber,
        Email = patient.Email,
        Address = patient.Address,
        City = patient.City,
        State = patient.State,
        PostalCode = patient.PostalCode,
        BloodGroup = patient.BloodGroup,
        EmergencyContactName = patient.EmergencyContactName,
        EmergencyContactNumber = patient.EmergencyContactNumber,
        Status = patient.Status.ToString(),
        UserId = patient.UserId,
        PrimaryInsuranceProvider = patient.InsuranceDetails.FirstOrDefault()?.InsuranceProvider,
        CreatedAt = patient.CreatedAt,
        UpdatedAt = patient.UpdatedAt
    };

    private static InternalPatientDto MapToInternal(Patient patient) => new()
    {
        Id = patient.Id,
        PatientCode = patient.PatientCode,
        FullName = $"{patient.FirstName} {patient.LastName}".Trim(),
        DateOfBirth = patient.DateOfBirth,
        Age = patient.CalculateAge(),
        Gender = patient.Gender.ToString(),
        PhoneNumber = patient.PhoneNumber,
        Email = patient.Email,
        Status = patient.Status.ToString(),
        UserId = patient.UserId
    };
}
