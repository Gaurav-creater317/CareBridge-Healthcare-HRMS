using CareBridge.HrmsService.Application.DTOs.Payroll;

namespace CareBridge.HrmsService.Application.Interfaces;

public interface IPayrollService
{
    Task<List<PayrollRunDto>> GetPayrollRunsAsync(
        int? year = null,
        int? month = null,
        string? status = null,
        CancellationToken cancellationToken = default);
    Task<PayrollRunDetailDto> GetPayrollRunByIdAsync(
        int id,
        string? search = null,
        int? departmentId = null,
        CancellationToken cancellationToken = default);
    Task<PayrollRunDetailDto> GeneratePayrollAsync(
        GeneratePayrollDto dto,
        int processedByUserId,
        CancellationToken cancellationToken = default);
    Task<PayrollRunDetailDto> RecalculateDraftPayrollAsync(
        int id,
        int processedByUserId,
        CancellationToken cancellationToken = default);
    Task<PayrollRunDto> LockPayrollAsync(int id, int userId, CancellationToken cancellationToken = default);
    Task<PayrollRunDto> ApprovePayrollAsync(int id, int userId, CancellationToken cancellationToken = default);
    Task<PayrollRunDto> DisbursePayrollAsync(int id, int userId, CancellationToken cancellationToken = default);
    Task<List<PayslipDto>> GetPayslipsByRunIdAsync(
        int payrollRunId,
        string? search = null,
        int? departmentId = null,
        CancellationToken cancellationToken = default);
    Task<List<PayslipDto>> SearchPayslipsAsync(
        int? year = null,
        int? month = null,
        int? departmentId = null,
        string? search = null,
        CancellationToken cancellationToken = default);
    Task<PayslipDto> GetPayslipByIdAsync(int payslipId, CancellationToken cancellationToken = default);
    Task<(byte[] Content, string FileName)> DownloadPayslipPdfAsync(int payslipId, CancellationToken cancellationToken = default);
}
