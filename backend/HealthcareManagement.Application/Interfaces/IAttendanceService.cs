using HealthcareManagement.Application.DTOs.Attendance;
using HealthcareManagement.Application.DTOs.PreAuthorization;

namespace HealthcareManagement.Application.Interfaces;

public interface IAttendanceService
{
    Task<AttendanceOverviewResponseDto> GetDailyOverviewAsync(
        DateOnly date,
        string? search = null,
        int? departmentId = null,
        string? status = null,
        CancellationToken cancellationToken = default);

    Task<List<AttendanceRecordDto>> GetByDateRangeAsync(
        DateOnly fromDate,
        DateOnly toDate,
        int? departmentId = null,
        string? status = null,
        string? search = null,
        CancellationToken cancellationToken = default);

    Task<AttendanceRecordDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<List<AttendanceRecordDto>> GetByEmployeeAsync(
        int employeeId,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        CancellationToken cancellationToken = default);

    Task<MonthlyAttendanceSummaryDto> GetMonthlySummaryAsync(
        int employeeId,
        int year,
        int month,
        CancellationToken cancellationToken = default);

    Task<AttendanceRecordDto> MarkAttendanceAsync(MarkAttendanceDto dto, CancellationToken cancellationToken = default);
    Task<AttendanceRecordDto> CheckInAsync(CheckInDto dto, CancellationToken cancellationToken = default);
    Task<AttendanceRecordDto> CheckOutAsync(CheckOutDto dto, CancellationToken cancellationToken = default);
    Task<AttendanceRecordDto> UpdateAttendanceAsync(int id, UpdateAttendanceDto dto, CancellationToken cancellationToken = default);
    Task<AttendanceCsvImportResultDto> ImportCsvAsync(UploadedFileDto file, CancellationToken cancellationToken = default);

    Task<(byte[] Content, string FileName)> ExportCsvAsync(
        DateOnly date,
        string? search = null,
        int? departmentId = null,
        string? status = null,
        CancellationToken cancellationToken = default);
}
