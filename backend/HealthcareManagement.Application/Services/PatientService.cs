using HealthcareManagement.Application.DTOs.Patient;
using HealthcareManagement.Application.Exceptions;
using HealthcareManagement.Application.Interfaces;
using HealthcareManagement.Application.Validators;
using HealthcareManagement.Domain.Entities;

namespace HealthcareManagement.Application.Services;

public class PatientService : IPatientService
{
    private readonly IPatientRepository _patientRepository;

    public PatientService(IPatientRepository patientRepository)
    {
        _patientRepository = patientRepository;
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
            EmergencyContactNumber = dto.EmergencyContactNumber.Trim()
        };

        await _patientRepository.AddAsync(patient, cancellationToken);
        return MapToResponse(patient);
    }

    public async Task<PagedResultDto<PatientResponseDto>> GetPatientsAsync(
        int page = 1,
        int pageSize = 10,
        string? search = null,
        string? sortBy = "createdAt",
        string? sortDir = "desc",
        CancellationToken cancellationToken = default)
    {
        var safePage = Math.Max(1, page);
        var safePageSize = Math.Clamp(pageSize, 1, 50);

        var (items, totalCount) = await _patientRepository.GetPagedAsync(
            safePage,
            safePageSize,
            search?.Trim(),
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
        var patient = await _patientRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Patient with ID {id} was not found.");

        return MapToResponse(patient);
    }

    public async Task<PatientResponseDto> UpdatePatientAsync(int id, UpdatePatientDto dto, CancellationToken cancellationToken = default)
    {
        PatientValidator.Validate(dto);

        var patient = await _patientRepository.GetByIdAsync(id, cancellationToken)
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

        await _patientRepository.UpdateAsync(patient, cancellationToken);
        return MapToResponse(patient);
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
        CreatedAt = patient.CreatedAt,
        UpdatedAt = patient.UpdatedAt
    };
}
