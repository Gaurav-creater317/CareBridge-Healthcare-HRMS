using CareBridge.HrmsService.Domain.Entities;
using CareBridge.HrmsService.Domain.Enums;

namespace CareBridge.HrmsService.Application.Interfaces;

public interface IAttendanceRepository
{
    Task<AttendanceRecord?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default);
    Task<AttendanceRecord?> GetByEmployeeAndDateAsync(int employeeId, DateOnly date, CancellationToken cancellationToken = default);
    Task<List<AttendanceRecord>> GetByDateAsync(DateOnly date, CancellationToken cancellationToken = default);
    Task<List<AttendanceRecord>> GetByDateRangeAsync(
        DateOnly fromDate,
        DateOnly toDate,
        int? departmentId = null,
        AttendanceStatus? status = null,
        string? search = null,
        CancellationToken cancellationToken = default);
    Task<List<AttendanceRecord>> GetByEmployeeAsync(
        int employeeId,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        CancellationToken cancellationToken = default);
    Task<List<Employee>> GetActiveEmployeesWithDepartmentAsync(CancellationToken cancellationToken = default);
    Task<List<Employee>> GetAllEmployeesWithDepartmentAsync(CancellationToken cancellationToken = default);
    Task<List<Holiday>> GetHolidaysInRangeAsync(DateOnly fromDate, DateOnly toDate, CancellationToken cancellationToken = default);
    Task AddAsync(AttendanceRecord record, CancellationToken cancellationToken = default);
    Task AddRangeAsync(IEnumerable<AttendanceRecord> records, CancellationToken cancellationToken = default);
    Task UpdateAsync(AttendanceRecord record, CancellationToken cancellationToken = default);
}
