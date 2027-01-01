using CareBridge.HrmsService.Application.DTOs.Payroll;

namespace CareBridge.HrmsService.Application.Interfaces;

public interface IPayslipPdfGenerator
{
    byte[] GeneratePayslipPdf(PayslipDto payslip);
}
