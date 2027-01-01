using CareBridge.HrmsService.Domain.Entities;
using CareBridge.HrmsService.Domain.Enums;

namespace CareBridge.HrmsService.Application.Interfaces;

public interface IPayrollRepository
{
    Task<List<PayrollRun>> GetAllRunsAsync(CancellationToken cancellationToken = default);
    Task<PayrollRun?> GetRunByIdWithPayslipsAsync(int id, CancellationToken cancellationToken = default);
    Task<PayrollRun?> GetRunByMonthAsync(string payrollMonth, CancellationToken cancellationToken = default);
    Task<List<Employee>> GetEligibleEmployeesForPeriodAsync(DateOnly monthEnd, CancellationToken cancellationToken = default);
    Task<List<AttendanceRecord>> GetAttendanceForMonthAsync(DateOnly monthStart, DateOnly monthEnd, CancellationToken cancellationToken = default);
    Task<PayrollRun> CreatePayrollRunWithPayslipsAsync(
        PayrollRun payrollRun,
        List<Payslip> payslips,
        CancellationToken cancellationToken = default);
    Task<bool> ReplaceDraftPayslipsAsync(
        PayrollRun updatedRun,
        List<Payslip> newPayslips,
        CancellationToken cancellationToken = default);
    Task<bool> TryTransitionRunStatusAsync(
        int payrollRunId,
        PayrollStatus expectedCurrentStatus,
        PayrollStatus targetStatus,
        int reviewerUserId,
        CancellationToken cancellationToken = default);
    Task<List<Payslip>> SearchPayslipsAsync(
        int? year = null,
        int? month = null,
        int? departmentId = null,
        string? search = null,
        CancellationToken cancellationToken = default);
    Task<Payslip?> GetPayslipByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default);
}
