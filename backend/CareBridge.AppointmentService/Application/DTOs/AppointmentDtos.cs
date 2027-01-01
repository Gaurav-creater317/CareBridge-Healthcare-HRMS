using System.ComponentModel.DataAnnotations;
using CareBridge.AppointmentService.Domain.Enums;

namespace CareBridge.AppointmentService.Application.DTOs;

public class CreateAppointmentDto
{
    public int PatientId { get; set; }

    [Required(ErrorMessage = "Doctor is required.")]
    public int DoctorUserId { get; set; }

    [Required]
    public DateOnly AppointmentDate { get; set; }

    [Required]
    public TimeOnly StartTime { get; set; }

    [Range(15, 120)]
    public int DurationMinutes { get; set; } = 30;

    [Required]
    [StringLength(50, MinimumLength = 2)]
    public string VisitType { get; set; } = "Office visit";

    [Required(ErrorMessage = "Reason for visit is required.")]
    [StringLength(500, MinimumLength = 2)]
    public string Reason { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Notes { get; set; }
}

public class RescheduleAppointmentDto
{
    [Required]
    public DateOnly AppointmentDate { get; set; }

    [Required]
    public TimeOnly StartTime { get; set; }

    [Range(15, 120)]
    public int DurationMinutes { get; set; } = 30;

    [StringLength(50)]
    public string? VisitType { get; set; }

    [StringLength(1000)]
    public string? Notes { get; set; }
}

public class UpdateAppointmentStatusDto
{
    [Required]
    [EnumDataType(typeof(AppointmentStatus))]
    public AppointmentStatus Status { get; set; }

    [StringLength(300)]
    public string? CancelledReason { get; set; }
}

public class AppointmentResponseDto
{
    public int Id { get; set; }
    public string AppointmentCode { get; set; } = string.Empty;
    public int PatientId { get; set; }
    public string PatientCode { get; set; } = string.Empty;
    public string PatientName { get; set; } = string.Empty;
    public int DoctorUserId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public DateOnly AppointmentDate { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public string VisitType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public DateTime? CheckedInAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public string? CancelledReason { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class DoctorSlotDto
{
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public bool IsAvailable { get; set; }
}

public class DoctorScheduleDto
{
    public int Id { get; set; }
    public int DoctorUserId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public DayOfWeek DayOfWeek { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public int SlotDurationMinutes { get; set; }
    public bool IsActive { get; set; }
}

public class UpsertDoctorScheduleDto
{
    [Required]
    public int DoctorUserId { get; set; }

    [Required]
    public DayOfWeek DayOfWeek { get; set; }

    [Required]
    public TimeOnly StartTime { get; set; }

    [Required]
    public TimeOnly EndTime { get; set; }

    [Range(15, 60)]
    public int SlotDurationMinutes { get; set; } = 30;

    public bool IsActive { get; set; } = true;
}

public class AppointmentMetricsDto
{
    public int TotalAppointments { get; set; }
    public int TodayAppointments { get; set; }
    public int ScheduledToday { get; set; }
    public int CheckedInToday { get; set; }
    public int CompletedToday { get; set; }
    public int CancelledCount { get; set; }
    public List<DailyVisitPointDto> WeeklyTrend { get; set; } = new();
}

public class DailyVisitPointDto
{
    public string DateLabel { get; set; } = string.Empty;
    public int Count { get; set; }
}
