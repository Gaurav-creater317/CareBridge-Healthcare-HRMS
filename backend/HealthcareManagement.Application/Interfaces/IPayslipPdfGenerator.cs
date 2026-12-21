using HealthcareManagement.Application.DTOs.Payroll;

namespace HealthcareManagement.Application.Interfaces;

public interface IPayslipPdfGenerator
{
    byte[] GeneratePayslipPdf(PayslipDto payslip);
}
