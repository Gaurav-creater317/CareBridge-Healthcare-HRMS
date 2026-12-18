using HealthcareManagement.Application.DTOs.Attendance;
using HealthcareManagement.Application.DTOs.PreAuthorization;
using HealthcareManagement.Application.Exceptions;
using HealthcareManagement.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HealthcareManagement.API.Controllers;

[ApiController]
[Route("api/hrms/attendance")]
[Authorize(Roles = "Admin")]
public class AttendanceController : ControllerBase
{
    private readonly IAttendanceService _attendanceService;

    public AttendanceController(IAttendanceService attendanceService)
    {
        _attendanceService = attendanceService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(AttendanceOverviewResponseDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<AttendanceOverviewResponseDto>> GetDailyOverview(
        [FromQuery] DateOnly? date = null,
        [FromQuery] string? search = null,
        [FromQuery] int? departmentId = null,
        [FromQuery] string? status = null,
        CancellationToken cancellationToken = default)
    {
        var targetDate = date ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var result = await _attendanceService.GetDailyOverviewAsync(
            targetDate,
            search,
            departmentId,
            status,
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("range")]
    [ProducesResponseType(typeof(List<AttendanceRecordDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<AttendanceRecordDto>>> GetByDateRange(
        [FromQuery] DateOnly fromDate,
        [FromQuery] DateOnly toDate,
        [FromQuery] int? departmentId = null,
        [FromQuery] string? status = null,
        [FromQuery] string? search = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _attendanceService.GetByDateRangeAsync(
            fromDate,
            toDate,
            departmentId,
            status,
            search,
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(AttendanceRecordDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AttendanceRecordDto>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var result = await _attendanceService.GetByIdAsync(id, cancellationToken);
        return Ok(result);
    }

    [HttpGet("employee/{employeeId:int}")]
    [ProducesResponseType(typeof(List<AttendanceRecordDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<AttendanceRecordDto>>> GetByEmployee(
        int employeeId,
        [FromQuery] DateOnly? fromDate = null,
        [FromQuery] DateOnly? toDate = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _attendanceService.GetByEmployeeAsync(
            employeeId,
            fromDate,
            toDate,
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("monthly-summary")]
    [ProducesResponseType(typeof(MonthlyAttendanceSummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MonthlyAttendanceSummaryDto>> GetMonthlySummary(
        [FromQuery] int employeeId,
        [FromQuery] int year,
        [FromQuery] int month,
        CancellationToken cancellationToken = default)
    {
        var result = await _attendanceService.GetMonthlySummaryAsync(
            employeeId,
            year,
            month,
            cancellationToken);

        return Ok(result);
    }

    [HttpPost]
    [ProducesResponseType(typeof(AttendanceRecordDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AttendanceRecordDto>> MarkAttendance(
        [FromBody] MarkAttendanceDto request,
        CancellationToken cancellationToken)
    {
        var created = await _attendanceService.MarkAttendanceAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPost("check-in")]
    [ProducesResponseType(typeof(AttendanceRecordDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AttendanceRecordDto>> CheckIn(
        [FromBody] CheckInDto request,
        CancellationToken cancellationToken)
    {
        var created = await _attendanceService.CheckInAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPost("check-out")]
    [ProducesResponseType(typeof(AttendanceRecordDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AttendanceRecordDto>> CheckOut(
        [FromBody] CheckOutDto request,
        CancellationToken cancellationToken)
    {
        var updated = await _attendanceService.CheckOutAsync(request, cancellationToken);
        return Ok(updated);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(AttendanceRecordDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AttendanceRecordDto>> UpdateAttendance(
        int id,
        [FromBody] UpdateAttendanceDto request,
        CancellationToken cancellationToken)
    {
        var updated = await _attendanceService.UpdateAttendanceAsync(id, request, cancellationToken);
        return Ok(updated);
    }

    [HttpPost("import")]
    [RequestSizeLimit(2 * 1024 * 1024)]
    [ProducesResponseType(typeof(AttendanceCsvImportResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AttendanceCsvImportResultDto>> ImportCsv(
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            throw new ValidationException("Please select a CSV file to upload.");
        }

        await using var stream = file.OpenReadStream();
        var uploaded = new UploadedFileDto
        {
            FileName = file.FileName,
            ContentType = file.ContentType,
            Length = file.Length,
            Content = stream
        };

        var result = await _attendanceService.ImportCsvAsync(uploaded, cancellationToken);
        return Ok(result);
    }

    [HttpGet("export")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ExportCsv(
        [FromQuery] DateOnly? date = null,
        [FromQuery] string? search = null,
        [FromQuery] int? departmentId = null,
        [FromQuery] string? status = null,
        CancellationToken cancellationToken = default)
    {
        var targetDate = date ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var (content, fileName) = await _attendanceService.ExportCsvAsync(
            targetDate,
            search,
            departmentId,
            status,
            cancellationToken);

        return File(content, "text/csv", fileName);
    }
}
