using CareBridge.HrmsService.Domain.Entities;

namespace CareBridge.HrmsService.Application.Interfaces;

public interface IHrmsDashboardRepository
{
    Task<List<Employee>> GetEmployeesWithDepartmentAsync(CancellationToken cancellationToken = default);
    Task<List<AttendanceRecord>> GetAttendanceForDateAsync(DateOnly date, CancellationToken cancellationToken = default);
    Task<Holiday?> GetHolidayForDateAsync(DateOnly date, CancellationToken cancellationToken = default);
    Task<int> GetPendingLeaveCountAsync(CancellationToken cancellationToken = default);
    Task<List<LeaveRequest>> GetRecentPendingLeavesAsync(int count, CancellationToken cancellationToken = default);
    Task<PayrollRun?> GetLatestPayrollRunAsync(CancellationToken cancellationToken = default);
    Task<int> GetPayslipCountForRunAsync(int payrollRunId, CancellationToken cancellationToken = default);
}
