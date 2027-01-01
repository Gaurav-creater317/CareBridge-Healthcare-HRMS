using System.Globalization;
using CareBridge.HrmsService.Application.DTOs.Dashboard;
using CareBridge.HrmsService.Application.Interfaces;
using CareBridge.HrmsService.Domain.Enums;

namespace CareBridge.HrmsService.Application.Services;

public class HrmsDashboardService : IHrmsDashboardService
{
    private readonly IHrmsDashboardRepository _dashboardRepository;

    public HrmsDashboardService(IHrmsDashboardRepository dashboardRepository)
    {
        _dashboardRepository = dashboardRepository;
    }

    public async Task<HrmsDashboardSummaryDto> GetSummaryAsync(
        DateOnly? date = null,
        CancellationToken cancellationToken = default)
    {
        var businessDate = date ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var isWeeklyOffToday = businessDate.DayOfWeek == DayOfWeek.Sunday;

        var holiday = await _dashboardRepository.GetHolidayForDateAsync(businessDate, cancellationToken);
        var employees = await _dashboardRepository.GetEmployeesWithDepartmentAsync(cancellationToken);
        var attendanceToday = await _dashboardRepository.GetAttendanceForDateAsync(businessDate, cancellationToken);
        var pendingLeaveCount = await _dashboardRepository.GetPendingLeaveCountAsync(cancellationToken);
        var recentPendingLeaves = await _dashboardRepository.GetRecentPendingLeavesAsync(5, cancellationToken);
        var latestPayroll = await _dashboardRepository.GetLatestPayrollRunAsync(cancellationToken);

        var activeEmployees = employees
            .Where(e => e.EmploymentStatus == EmploymentStatus.Active)
            .ToList();

        var employeeSummary = new HrmsEmployeeSummaryDto
        {
            TotalEmployees = employees.Count,
            ActiveEmployees = activeEmployees.Count,
            InactiveEmployees = employees.Count - activeEmployees.Count
        };

        var attendanceByEmployeeId = attendanceToday.ToDictionary(a => a.EmployeeId);

        var todayAttendance = new HrmsTodayAttendanceDto();
        var incompletePunchesCount = 0;

        foreach (var emp in activeEmployees)
        {
            if (!attendanceByEmployeeId.TryGetValue(emp.Id, out var rec))
            {
                todayAttendance.NotMarked++;
                continue;
            }

            switch (rec.Status)
            {
                case AttendanceStatus.Present:
                    todayAttendance.Present++;
                    if (rec.IsLate)
                    {
                        todayAttendance.LateArrivals++;
                    }
                    if (rec.CheckInTime.HasValue && !rec.CheckOutTime.HasValue)
                    {
                        incompletePunchesCount++;
                    }
                    break;

                case AttendanceStatus.HalfDay:
                    todayAttendance.HalfDay++;
                    if (rec.IsLate)
                    {
                        todayAttendance.LateArrivals++;
                    }
                    if (rec.CheckInTime.HasValue && !rec.CheckOutTime.HasValue)
                    {
                        incompletePunchesCount++;
                    }
                    break;

                case AttendanceStatus.Absent:
                    todayAttendance.Absent++;
                    break;

                case AttendanceStatus.PaidLeave:
                    todayAttendance.OnLeave++;
                    break;
            }
        }

        var departmentSummary = activeEmployees
            .GroupBy(e => new
            {
                DepartmentId = e.DepartmentId,
                DepartmentName = e.Department?.Name ?? "Unassigned"
            })
            .Select(group =>
            {
                var deptDto = new HrmsDepartmentAttendanceDto
                {
                    DepartmentId = group.Key.DepartmentId,
                    DepartmentName = group.Key.DepartmentName,
                    TotalEmployees = group.Count()
                };

                foreach (var emp in group)
                {
                    if (!attendanceByEmployeeId.TryGetValue(emp.Id, out var rec))
                    {
                        deptDto.NotMarked++;
                        continue;
                    }

                    switch (rec.Status)
                    {
                        case AttendanceStatus.Present:
                            deptDto.Present++;
                            break;
                        case AttendanceStatus.HalfDay:
                            deptDto.HalfDay++;
                            break;
                        case AttendanceStatus.Absent:
                            deptDto.Absent++;
                            break;
                        case AttendanceStatus.PaidLeave:
                            deptDto.OnLeave++;
                            break;
                    }
                }

                return deptDto;
            })
            .OrderBy(d => d.DepartmentName)
            .ToList();

        var pendingSummary = new HrmsPendingLeaveSummaryDto
        {
            TotalPending = pendingLeaveCount,
            RecentRequests = recentPendingLeaves.Select(l => new HrmsRecentPendingLeaveDto
            {
                Id = l.Id,
                EmployeeId = l.EmployeeId,
                EmployeeCode = l.Employee.EmployeeCode,
                EmployeeName = $"{l.Employee.FirstName} {l.Employee.LastName}".Trim(),
                DepartmentName = l.Employee.Department?.Name ?? "Unassigned",
                LeaveType = l.LeaveType.ToString(),
                FromDate = l.FromDate,
                ToDate = l.ToDate,
                AppliedDate = l.CreatedAt
            }).ToList()
        };

        HrmsLatestPayrollDto? latestPayrollDto = null;
        if (latestPayroll is not null)
        {
            var (year, month) = ParsePayrollMonth(latestPayroll.PayrollMonth);
            var payslipCount = await _dashboardRepository.GetPayslipCountForRunAsync(latestPayroll.Id, cancellationToken);

            latestPayrollDto = new HrmsLatestPayrollDto
            {
                Id = latestPayroll.Id,
                PayrollMonth = latestPayroll.PayrollMonth,
                Year = year,
                Month = month,
                Status = latestPayroll.Status.ToString(),
                TotalEmployees = payslipCount,
                GrossPayroll = latestPayroll.TotalGrossEarnings,
                TotalDeductions = latestPayroll.TotalDeductions,
                NetPay = latestPayroll.TotalNetPay,
                CreatedDate = latestPayroll.CreatedAt
            };
        }

        var alerts = BuildAttentionAlerts(
            businessDate,
            holiday is not null,
            isWeeklyOffToday,
            todayAttendance.NotMarked,
            incompletePunchesCount,
            pendingLeaveCount,
            latestPayrollDto);

        return new HrmsDashboardSummaryDto
        {
            BusinessDate = businessDate,
            IsHolidayToday = holiday is not null,
            HolidayName = holiday?.Name,
            IsWeeklyOffToday = isWeeklyOffToday,
            GeneratedAtUtc = DateTime.UtcNow,
            EmployeeSummary = employeeSummary,
            TodayAttendanceSummary = todayAttendance,
            DepartmentAttendanceSummary = departmentSummary,
            PendingLeaveSummary = pendingSummary,
            LatestPayrollSummary = latestPayrollDto,
            AttentionAlerts = alerts
        };
    }

    private static List<HrmsAttentionAlertDto> BuildAttentionAlerts(
        DateOnly businessDate,
        bool isHolidayToday,
        bool isWeeklyOffToday,
        int notMarkedCount,
        int incompletePunchesCount,
        int pendingLeaveCount,
        HrmsLatestPayrollDto? latestPayroll)
    {
        var alerts = new List<HrmsAttentionAlertDto>();

        if (pendingLeaveCount > 0)
        {
            alerts.Add(new HrmsAttentionAlertDto
            {
                Title = "Pending Leave Requests",
                Description = $"{pendingLeaveCount} leave request(s) are waiting for Admin review.",
                Type = "Warning",
                NavigationTarget = "/hrms/leaves"
            });
        }

        if (!isHolidayToday && !isWeeklyOffToday && notMarkedCount > 0)
        {
            alerts.Add(new HrmsAttentionAlertDto
            {
                Title = "Attendance Pending Today",
                Description = $"{notMarkedCount} active employee(s) have not been marked for {businessDate:yyyy-MM-dd}.",
                Type = "Info",
                NavigationTarget = "/hrms/attendance"
            });
        }

        if (incompletePunchesCount > 0)
        {
            alerts.Add(new HrmsAttentionAlertDto
            {
                Title = "Incomplete Attendance Punches",
                Description = $"{incompletePunchesCount} employee(s) checked in today without a check-out time.",
                Type = "Warning",
                NavigationTarget = "/hrms/attendance"
            });
        }

        if (latestPayroll is not null)
        {
            if (latestPayroll.Status == PayrollStatus.Draft.ToString())
            {
                alerts.Add(new HrmsAttentionAlertDto
                {
                    Title = "Payroll Still in Draft",
                    Description = $"Payroll run for {latestPayroll.PayrollMonth} is still in Draft and can be locked after verification.",
                    Type = "Info",
                    NavigationTarget = $"/hrms/payroll/{latestPayroll.Id}"
                });
            }
            else if (latestPayroll.Status == PayrollStatus.Locked.ToString())
            {
                alerts.Add(new HrmsAttentionAlertDto
                {
                    Title = "Payroll Awaiting Approval",
                    Description = $"Locked payroll run for {latestPayroll.PayrollMonth} is waiting for Admin approval.",
                    Type = "Warning",
                    NavigationTarget = $"/hrms/payroll/{latestPayroll.Id}"
                });
            }
            else if (latestPayroll.Status == PayrollStatus.Approved.ToString())
            {
                alerts.Add(new HrmsAttentionAlertDto
                {
                    Title = "Payroll Ready for Disbursement",
                    Description = $"Approved payroll run for {latestPayroll.PayrollMonth} is ready to be marked Disbursed.",
                    Type = "Info",
                    NavigationTarget = $"/hrms/payroll/{latestPayroll.Id}"
                });
            }
        }

        return alerts;
    }

    private static (int Year, int Month) ParsePayrollMonth(string payrollMonth)
    {
        if (DateOnly.TryParseExact(
            $"{payrollMonth}-01",
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var parsed))
        {
            return (parsed.Year, parsed.Month);
        }

        return (DateTime.UtcNow.Year, DateTime.UtcNow.Month);
    }
}
