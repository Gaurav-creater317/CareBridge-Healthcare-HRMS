using System.Globalization;
using System.Text;
using CareBridge.HrmsService.Application.DTOs.Payroll;
using CareBridge.HrmsService.Application.Interfaces;

namespace CareBridge.HrmsService.Infrastructure.Services;

public class PayslipPdfGeneratorService : IPayslipPdfGenerator
{
    public byte[] GeneratePayslipPdf(PayslipDto payslip)
    {
        var contentStream = BuildPageContent(payslip);
        return AssembleSinglePagePdf(contentStream);
    }

    private static string BuildPageContent(PayslipDto payslip)
    {
        var sb = new StringBuilder();
        var periodLabel = FormatPeriod(payslip.Year, payslip.Month);

        sb.AppendLine("0.11 0.45 0.43 rg");
        sb.AppendLine("40 760 515 52 re f");
        AppendText(sb, "F2", 16, 54, 790, "CareBridge Healthcare - Employee Payslip", "1 1 1");
        AppendText(sb, "F1", 10, 54, 772, $"Pay Period: {periodLabel}   |   Status: {payslip.PayrollStatus}   |   Payslip #{payslip.Id}", "0.90 0.98 0.97");

        sb.AppendLine("0.88 0.90 0.92 RG 0.8 w");
        sb.AppendLine("40 662 515 86 re S");
        AppendText(sb, "F2", 11, 52, 728, "EMPLOYEE & ATTENDANCE SUMMARY", "0.10 0.16 0.24");
        AppendText(sb, "F1", 10, 52, 710, $"Employee: {payslip.EmployeeName} ({payslip.EmployeeCode})", "0.15 0.20 0.28");
        AppendText(sb, "F1", 10, 320, 710, $"Department: {payslip.DepartmentName}", "0.15 0.20 0.28");
        AppendText(sb, "F1", 10, 52, 694, $"Designation: {payslip.Designation} ({payslip.Shift} Shift)", "0.15 0.20 0.28");
        AppendText(sb, "F1", 10, 320, 694, $"Working Days: {payslip.TotalDays}  |  Paid Days: {payslip.PaidDays:0.##}  |  LOP: {payslip.LopDays:0.##}", "0.15 0.20 0.28");
        AppendText(sb, "F1", 10, 52, 676, $"Present: {payslip.PresentDays}  |  Half-Day: {payslip.HalfDays}  |  PaidLeave: {payslip.PaidLeaveDays}  |  Absent: {payslip.AbsentDays}  |  OT Hrs: {payslip.OvertimeHours:0.##}", "0.25 0.32 0.40");

        var earnings = new List<(string Label, decimal Amount)>
        {
            ("Basic Salary", payslip.BasicAmount),
            ("HRA", payslip.HraAmount),
            ("Special Allowance", payslip.SpecialAllowanceAmount),
            ($"Overtime ({payslip.OvertimeHours:0.##} hrs)", payslip.OvertimeAmount),
            ($"Night Allowance ({payslip.NightShifts})", payslip.NightAllowanceAmount)
        };
        foreach (var item in payslip.CustomEarnings)
        {
            earnings.Add((item.Name, item.Amount));
        }

        var deductions = new List<(string Label, decimal Amount)>
        {
            ("Provident Fund (PF)", payslip.PfAmount),
            ("ESI", payslip.EsiAmount),
            ("Professional Tax", payslip.ProfessionalTaxAmount),
            ("TDS (Income Tax)", payslip.TdsAmount),
            ($"Loss of Pay ({payslip.LopDays:0.##} d info)", payslip.LopAmount)
        };
        foreach (var item in payslip.CustomDeductions)
        {
            deductions.Add((item.Name, item.Amount));
        }

        var maxRows = Math.Max(earnings.Count, deductions.Count);
        var rowHeight = 18;
        var tableTop = 644;
        var tableHeight = 46 + (maxRows * rowHeight);
        var tableBottom = tableTop - tableHeight;

        sb.AppendLine($"40 {tableBottom} 250 {tableHeight} re S");
        sb.AppendLine($"305 {tableBottom} 250 {tableHeight} re S");

        sb.AppendLine("0.94 0.96 0.97 rg");
        sb.AppendLine($"41 {tableTop - 22} 248 21 re f");
        sb.AppendLine($"306 {tableTop - 22} 248 21 re f");

        AppendText(sb, "F2", 10, 52, tableTop - 15, "EARNINGS", "0.08 0.35 0.33");
        AppendText(sb, "F2", 10, 225, tableTop - 15, "AMOUNT", "0.08 0.35 0.33");
        AppendText(sb, "F2", 10, 317, tableTop - 15, "DEDUCTIONS", "0.65 0.15 0.18");
        AppendText(sb, "F2", 10, 490, tableTop - 15, "AMOUNT", "0.65 0.15 0.18");

        var y = tableTop - 38;
        for (var i = 0; i < maxRows; i++)
        {
            if (i < earnings.Count)
            {
                AppendText(sb, "F1", 9, 52, y, Truncate(earnings[i].Label, 28), "0.15 0.20 0.28");
                AppendText(sb, "F1", 9, 225, y, FormatRs(earnings[i].Amount), "0.15 0.20 0.28");
            }
            if (i < deductions.Count)
            {
                AppendText(sb, "F1", 9, 317, y, Truncate(deductions[i].Label, 28), "0.15 0.20 0.28");
                AppendText(sb, "F1", 9, 490, y, FormatRs(deductions[i].Amount), "0.15 0.20 0.28");
            }
            y -= rowHeight;
        }

        AppendText(sb, "F2", 10, 52, tableBottom + 8, "Gross Earnings", "0.08 0.35 0.33");
        AppendText(sb, "F2", 10, 225, tableBottom + 8, FormatRs(payslip.GrossEarnings), "0.08 0.35 0.33");
        AppendText(sb, "F2", 10, 317, tableBottom + 8, "Total Deductions", "0.65 0.15 0.18");
        AppendText(sb, "F2", 10, 490, tableBottom + 8, FormatRs(payslip.TotalDeductions), "0.65 0.15 0.18");

        var netBoxY = tableBottom - 62;
        sb.AppendLine("0.93 0.98 0.97 rg");
        sb.AppendLine($"40 {netBoxY} 515 44 re f");
        sb.AppendLine("0.11 0.45 0.43 RG");
        sb.AppendLine($"40 {netBoxY} 515 44 re S");
        AppendText(sb, "F2", 11, 54, netBoxY + 18, "NET PAYABLE SALARY:", "0.10 0.16 0.24");
        AppendText(sb, "F2", 14, 380, netBoxY + 16, FormatRs(payslip.NetPay), "0.08 0.45 0.41");

        AppendText(sb, "F1", 8, 40, netBoxY - 22, $"Generated from CareBridge HRMS Payroll Run #{payslip.PayrollRunId} on {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC.", "0.45 0.50 0.56");

        return sb.ToString();
    }

    private static byte[] AssembleSinglePagePdf(string streamContent)
    {
        var streamBytes = Encoding.ASCII.GetBytes(streamContent);
        var ms = new MemoryStream();

        void WriteAscii(string text)
        {
            var bytes = Encoding.ASCII.GetBytes(text);
            ms.Write(bytes, 0, bytes.Length);
        }

        WriteAscii("%PDF-1.4\n");

        var offsets = new long[6];

        offsets[1] = ms.Position;
        WriteAscii("1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");

        offsets[2] = ms.Position;
        WriteAscii("2 0 obj\n<< /Type /Pages /Kids [3 0 R] /Count 1 >>\nendobj\n");

        offsets[3] = ms.Position;
        WriteAscii("3 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 4 0 R /F2 5 0 R >> >> /Contents 6 0 R >>\nendobj\n");

        offsets[4] = ms.Position;
        WriteAscii("4 0 obj\n<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>\nendobj\n");

        offsets[5] = ms.Position;
        WriteAscii("5 0 obj\n<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold >>\nendobj\n");

        var obj6Offset = ms.Position;
        WriteAscii($"6 0 obj\n<< /Length {streamBytes.Length} >>\nstream\n");
        ms.Write(streamBytes, 0, streamBytes.Length);
        WriteAscii("endstream\nendobj\n");

        var xrefOffset = ms.Position;
        WriteAscii("xref\n0 7\n");
        WriteAscii("0000000000 65535 f \n");
        for (var i = 1; i <= 5; i++)
        {
            WriteAscii($"{offsets[i]:D10} 00000 n \n");
        }
        WriteAscii($"{obj6Offset:D10} 00000 n \n");

        WriteAscii($"trailer\n<< /Size 7 /Root 1 0 R >>\nstartxref\n{xrefOffset}\n%%EOF\n");
        return ms.ToArray();
    }

    private static void AppendText(StringBuilder sb, string font, int size, int x, int y, string text, string rgb)
    {
        sb.AppendLine("BT");
        sb.AppendLine($"/{font} {size} Tf");
        sb.AppendLine($"{rgb} rg");
        sb.AppendLine($"1 0 0 1 {x} {y} Tm");
        sb.AppendLine($"({EscapePdfText(text)}) Tj");
        sb.AppendLine("ET");
    }

    private static string EscapePdfText(string input)
    {
        var asciiOnly = new StringBuilder(input.Length);
        foreach (var ch in input)
        {
            if (ch == '\\')
            {
                asciiOnly.Append("\\\\");
            }
            else if (ch == '(')
            {
                asciiOnly.Append("\\(");
            }
            else if (ch == ')')
            {
                asciiOnly.Append("\\)");
            }
            else if (ch >= 32 && ch <= 126)
            {
                asciiOnly.Append(ch);
            }
            else
            {
                asciiOnly.Append(' ');
            }
        }
        return asciiOnly.ToString();
    }

    private static string FormatPeriod(int year, int month)
    {
        var monthName = CultureInfo.InvariantCulture.DateTimeFormat.GetMonthName(month);
        return $"{monthName} {year}";
    }

    private static string FormatRs(decimal amount) => $"Rs. {amount.ToString("N2", CultureInfo.InvariantCulture)}";

    private static string Truncate(string value, int maxLen) =>
        value.Length <= maxLen ? value : $"{value[..(maxLen - 3)]}...";
}
