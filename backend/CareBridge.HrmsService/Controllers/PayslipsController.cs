using CareBridge.HrmsService.Application.DTOs.Payroll;
using CareBridge.HrmsService.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CareBridge.HrmsService.Controllers;

[ApiController]
[Route("api/hrms/payslips")]
[Authorize(Roles = "Admin")]
public class PayslipsController : ControllerBase
{
    private readonly IPayrollService _payrollService;

    public PayslipsController(IPayrollService payrollService)
    {
        _payrollService = payrollService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(List<PayslipDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<PayslipDto>>> SearchPayslips(
        [FromQuery] int? year = null,
        [FromQuery] int? month = null,
        [FromQuery] int? departmentId = null,
        [FromQuery] string? search = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _payrollService.SearchPayslipsAsync(year, month, departmentId, search, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(PayslipDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PayslipDto>> GetPayslipById(int id, CancellationToken cancellationToken)
    {
        var result = await _payrollService.GetPayslipByIdAsync(id, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:int}/download")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DownloadPayslipPdf(int id, CancellationToken cancellationToken)
    {
        var (content, fileName) = await _payrollService.DownloadPayslipPdfAsync(id, cancellationToken);
        return File(content, "application/pdf", fileName);
    }
}
