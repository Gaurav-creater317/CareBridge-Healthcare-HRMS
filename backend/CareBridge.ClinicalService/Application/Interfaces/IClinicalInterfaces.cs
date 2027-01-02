using CareBridge.ClinicalService.Application.DTOs;
using CareBridge.ClinicalService.Domain.Entities;
using CareBridge.ClinicalService.Domain.Enums;
using CareBridge.Shared.Models;

namespace CareBridge.ClinicalService.Application.Interfaces;

public sealed record PatientLookupDto(int Id, string PatientCode, string FullName, string Status, int? UserId);
public sealed record IdentityUserLookupDto(int Id, string FullName, string Username, string Role, bool IsActive);
public sealed record AppointmentLookupDto(int Id, int PatientId, int DoctorUserId, string VisitType, DateOnly AppointmentDate);

public interface IPatientInternalClient
{
    Task<PatientLookupDto?> GetPatientByIdAsync(int patientId, CancellationToken cancellationToken = default);
    Task<PatientLookupDto?> GetPatientByUserIdAsync(int userId, CancellationToken cancellationToken = default);
}

public interface IIdentityInternalClient
{
    Task<IdentityUserLookupDto?> GetUserByIdAsync(int userId, CancellationToken cancellationToken = default);
    Task<List<IdentityUserLookupDto>> GetUsersByRoleAsync(string role, CancellationToken cancellationToken = default);
}

public interface IAppointmentInternalClient
{
    Task<AppointmentLookupDto?> GetAppointmentByIdAsync(int appointmentId, CancellationToken cancellationToken = default);
}

public interface IClinicalRepository
{
    Task<Encounter?> GetEncounterByIdAsync(int id, bool includeDetails = false, CancellationToken cancellationToken = default);
    Task<(List<Encounter> Items, int TotalCount)> GetEncountersPagedAsync(
        int page,
        int pageSize,
        string? status,
        int? patientId,
        int? providerUserId,
        string? search,
        CancellationToken cancellationToken = default);
    Task<string> GenerateNextEncounterCodeAsync(CancellationToken cancellationToken = default);
    Task AddEncounterAsync(Encounter encounter, CancellationToken cancellationToken = default);
    Task UpdateEncounterAsync(Encounter encounter, CancellationToken cancellationToken = default);

    Task<List<Vital>> GetVitalsByEncounterAsync(int encounterId, CancellationToken cancellationToken = default);
    Task AddVitalAsync(Vital vital, CancellationToken cancellationToken = default);

    Task<SoapNote?> GetSoapNoteByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<SoapNote?> GetSoapNoteByEncounterIdAsync(int encounterId, CancellationToken cancellationToken = default);
    Task<(List<SoapNote> Items, int TotalCount)> GetSoapNotesPagedAsync(int page, int pageSize, string? status, string? search, int? providerUserId = null, CancellationToken cancellationToken = default);
    Task<List<Encounter>> GetSignedEncountersForPatientAsync(int patientId, CancellationToken cancellationToken = default);
    Task AddSoapNoteAsync(SoapNote note, CancellationToken cancellationToken = default);
    Task UpdateSoapNoteAsync(SoapNote note, CancellationToken cancellationToken = default);
    Task AddSoapAmendmentAsync(SoapNoteAmendment amendment, CancellationToken cancellationToken = default);

    Task<Prescription?> GetPrescriptionByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<(List<Prescription> Items, int TotalCount)> GetPrescriptionsPagedAsync(int page, int pageSize, int? patientId, string? status, string? search, int? prescribedByUserId = null, CancellationToken cancellationToken = default);
    Task<string> GenerateNextPrescriptionCodeAsync(CancellationToken cancellationToken = default);
    Task AddPrescriptionAsync(Prescription prescription, CancellationToken cancellationToken = default);
    Task UpdatePrescriptionAsync(Prescription prescription, CancellationToken cancellationToken = default);

    Task<ClinicalMetricsDto> GetMetricsAsync(int? providerUserId = null, CancellationToken cancellationToken = default);
}

public interface IEncounterAppService
{
    Task<PagedResultDto<EncounterResponseDto>> GetEncountersAsync(int page = 1, int pageSize = 20, string? status = null, int? patientId = null, int? providerUserId = null, string? search = null, CancellationToken cancellationToken = default);
    Task<EncounterResponseDto> GetByIdAsync(int id, int? doctorScopeUserId = null, CancellationToken cancellationToken = default);
    Task<EncounterResponseDto> CreateAsync(CreateEncounterDto dto, CancellationToken cancellationToken = default);
    Task<EncounterResponseDto> UpdateStatusAsync(int id, EncounterStatus status, int? doctorScopeUserId = null, CancellationToken cancellationToken = default);
}

public interface IVitalAppService
{
    Task<List<VitalResponseDto>> GetByEncounterAsync(int encounterId, int? doctorScopeUserId = null, CancellationToken cancellationToken = default);
    Task<VitalResponseDto> RecordVitalAsync(RecordVitalDto dto, int userId, string fullName, int? doctorScopeUserId = null, CancellationToken cancellationToken = default);
}

public interface ISoapNoteAppService
{
    Task<PagedResultDto<SoapNoteResponseDto>> GetAllAsync(int page = 1, int pageSize = 20, string? status = null, string? search = null, int? providerUserId = null, CancellationToken cancellationToken = default);
    Task<SoapNoteResponseDto?> GetByEncounterAsync(int encounterId, int? doctorScopeUserId = null, CancellationToken cancellationToken = default);
    Task<SoapNoteResponseDto> GetByIdAsync(int id, int? doctorScopeUserId = null, CancellationToken cancellationToken = default);
    Task<SoapNoteResponseDto> SaveDraftAsync(SaveSoapDraftDto dto, int? doctorScopeUserId = null, CancellationToken cancellationToken = default);
    Task<SoapNoteResponseDto> SignAsync(int id, int doctorUserId, string doctorName, CancellationToken cancellationToken = default);
    Task<SoapNoteResponseDto> AddAmendmentAsync(int id, CreateSoapAmendmentDto dto, int doctorUserId, string doctorName, CancellationToken cancellationToken = default);
    Task<List<PatientVisitSummaryDto>> GetMySignedVisitSummariesAsync(int patientUserId, CancellationToken cancellationToken = default);
}

public interface IPrescriptionAppService
{
    Task<PagedResultDto<PrescriptionResponseDto>> GetAllAsync(int page = 1, int pageSize = 20, int? patientId = null, string? status = null, string? search = null, int? prescribedByUserId = null, CancellationToken cancellationToken = default);
    Task<PagedResultDto<PrescriptionResponseDto>> GetMyPrescriptionsAsync(int patientUserId, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default);
    Task<PrescriptionResponseDto> CreateAsync(CreatePrescriptionDto dto, int doctorUserId, string doctorName, CancellationToken cancellationToken = default);
    Task<PrescriptionResponseDto> UpdateStatusAsync(int id, PrescriptionStatus status, int? doctorScopeUserId = null, CancellationToken cancellationToken = default);
}
