namespace CareBridge.HrmsService.Domain.Enums;

public enum EmployeeShift
{
    Day = 1,
    Night = 2
}

public enum EmploymentStatus
{
    Active = 1,
    Inactive = 2,
    OnLeave = 3,
    Resigned = 4
}

public enum AttendanceStatus
{
    Present = 1,
    Absent = 2,
    HalfDay = 3,
    PaidLeave = 4
}

public enum LeaveType
{
    Sick = 1,
    Casual = 2,
    Earned = 3,
    Unpaid = 4
}

public enum LeaveStatus
{
    Pending = 1,
    Approved = 2,
    Rejected = 3
}

public enum SalaryComponentType
{
    Earning = 1,
    Deduction = 2
}

public enum SalaryCalculationMode
{
    Fixed = 1,
    PercentOfGross = 2
}

public enum PayrollStatus
{
    Draft = 1,
    Locked = 2,
    Approved = 3,
    Disbursed = 4
}
