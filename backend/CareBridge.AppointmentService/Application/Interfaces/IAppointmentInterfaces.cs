using CareBridge.AppointmentService.Application.DTOs;
using CareBridge.AppointmentService.Domain.Entities;
using CareBridge.AppointmentService.Domain.Enums;
using CareBridge.Shared.Models;

namespace CareBridge.AppointmentService.Application.Interfaces;

public sealed record PatientLookupDto(
    int Id,
    string PatientCode,
    string FullName,
    string Status,
    int? UserId);

public sealed record IdentityUserLookupDto(
    int Id,
    string FullName,
    string Username,
    string Role,
    bool IsActive);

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

public interface IAppointmentRepository
{
    Task<Appointment?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<(List<Appointment> Items, int TotalCount)> GetPagedAsync(
        int page,
        int pageSize,
        DateOnly? date,
        AppointmentStatus? status,
        int? doctorUserId,
        int? patientId,
        string? search,
        CancellationToken cancellationToken = default);
    Task<List<Appointment>> GetForDoctorAndDateAsync(
        int doctorUserId,
        DateOnly date,
        int? excludeAppointmentId = null,
        CancellationToken cancellationToken = default);
    Task<string> GenerateNextCodeAsync(CancellationToken cancellationToken = default);
    Task AddAsync(Appointment appointment, CancellationToken cancellationToken = default);
    Task UpdateAsync(Appointment appointment, CancellationToken cancellationToken = default);
    Task<List<DoctorSchedule>> GetSchedulesAsync(int? doctorUserId = null, CancellationToken cancellationToken = default);
    Task<DoctorSchedule?> GetScheduleForDayAsync(int doctorUserId, DayOfWeek day, CancellationToken cancellationToken = default);
    Task UpsertScheduleAsync(DoctorSchedule schedule, CancellationToken cancellationToken = default);
    Task<AppointmentMetricsDto> GetMetricsAsync(DateOnly today, int? doctorUserId = null, CancellationToken cancellationToken = default);
}

public interface IAppointmentAppService
{
    Task<PagedResultDto<AppointmentResponseDto>> GetAppointmentsAsync(
        int page = 1,
        int pageSize = 20,
        DateOnly? date = null,
        string? status = null,
        int? doctorUserId = null,
        int? patientId = null,
        string? search = null,
        CancellationToken cancellationToken = default);
    Task<PagedResultDto<AppointmentResponseDto>> GetMyAppointmentsAsync(
        int userId,
        string role,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default);
    Task<AppointmentResponseDto> GetByIdAsync(int id, int currentUserId, string currentRole, CancellationToken cancellationToken = default);
    Task<AppointmentResponseDto> CreateAsync(CreateAppointmentDto dto, int currentUserId, string currentRole, CancellationToken cancellationToken = default);
    Task<AppointmentResponseDto> RescheduleAsync(int id, RescheduleAppointmentDto dto, int currentUserId, string currentRole, CancellationToken cancellationToken = default);
    Task<AppointmentResponseDto> UpdateStatusAsync(int id, UpdateAppointmentStatusDto dto, int currentUserId, string currentRole, CancellationToken cancellationToken = default);
    Task<List<DoctorSlotDto>> GetDoctorSlotsAsync(int doctorUserId, DateOnly date, CancellationToken cancellationToken = default);
    Task<List<DoctorScheduleDto>> GetSchedulesAsync(int? doctorUserId = null, CancellationToken cancellationToken = default);
    Task<DoctorScheduleDto> UpsertScheduleAsync(UpsertDoctorScheduleDto dto, CancellationToken cancellationToken = default);
    Task<AppointmentMetricsDto> GetMetricsAsync(int? doctorUserId = null, CancellationToken cancellationToken = default);
    Task<AppointmentResponseDto> GetInternalByIdAsync(int id, CancellationToken cancellationToken = default);
}
