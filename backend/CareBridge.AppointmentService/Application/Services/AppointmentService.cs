using CareBridge.AppointmentService.Application.DTOs;
using CareBridge.AppointmentService.Application.Interfaces;
using CareBridge.AppointmentService.Domain.Entities;
using CareBridge.AppointmentService.Domain.Enums;
using CareBridge.Shared.Exceptions;
using CareBridge.Shared.Models;

namespace CareBridge.AppointmentService.Application.Services;

public class AppointmentAppService : IAppointmentAppService
{
    private readonly IAppointmentRepository _repository;
    private readonly IPatientInternalClient _patientClient;
    private readonly IIdentityInternalClient _identityClient;

    public AppointmentAppService(
        IAppointmentRepository repository,
        IPatientInternalClient patientClient,
        IIdentityInternalClient identityClient)
    {
        _repository = repository;
        _patientClient = patientClient;
        _identityClient = identityClient;
    }

    public async Task<PagedResultDto<AppointmentResponseDto>> GetAppointmentsAsync(
        int page = 1,
        int pageSize = 20,
        DateOnly? date = null,
        string? status = null,
        int? doctorUserId = null,
        int? patientId = null,
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        var safePage = Math.Max(1, page);
        var safePageSize = Math.Clamp(pageSize, 1, 50);

        AppointmentStatus? parsedStatus = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<AppointmentStatus>(status.Trim(), true, out var statusEnum))
            {
                throw new ValidationException("Invalid appointment status filter.");
            }
            parsedStatus = statusEnum;
        }

        var (items, totalCount) = await _repository.GetPagedAsync(
            safePage,
            safePageSize,
            date,
            parsedStatus,
            doctorUserId,
            patientId,
            search?.Trim(),
            cancellationToken);

        return new PagedResultDto<AppointmentResponseDto>
        {
            Items = items.Select(MapToResponse).ToList(),
            TotalCount = totalCount,
            Page = safePage,
            PageSize = safePageSize
        };
    }

    public async Task<PagedResultDto<AppointmentResponseDto>> GetMyAppointmentsAsync(
        int userId,
        string role,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var safePage = Math.Max(1, page);
        var safePageSize = Math.Clamp(pageSize, 1, 50);

        int? doctorFilter = null;
        int? patientFilter = null;

        if (role.Equals("Doctor", StringComparison.OrdinalIgnoreCase))
        {
            doctorFilter = userId;
        }
        else if (role.Equals("Patient", StringComparison.OrdinalIgnoreCase))
        {
            var myPatient = await _patientClient.GetPatientByUserIdAsync(userId, cancellationToken)
                ?? throw new NotFoundException("No patient profile is linked to your account.");
            patientFilter = myPatient.Id;
        }
        else
        {
            throw new ForbiddenException("Only Doctor and Patient roles have personal appointment queues.");
        }

        var (items, totalCount) = await _repository.GetPagedAsync(
            safePage,
            safePageSize,
            date: null,
            status: null,
            doctorUserId: doctorFilter,
            patientId: patientFilter,
            search: null,
            cancellationToken);

        return new PagedResultDto<AppointmentResponseDto>
        {
            Items = items.Select(MapToResponse).ToList(),
            TotalCount = totalCount,
            Page = safePage,
            PageSize = safePageSize
        };
    }

    public async Task<AppointmentResponseDto> GetByIdAsync(
        int id,
        int currentUserId,
        string currentRole,
        CancellationToken cancellationToken = default)
    {
        var appointment = await _repository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Appointment with ID {id} was not found.");

        if (currentRole.Equals("Patient", StringComparison.OrdinalIgnoreCase))
        {
            var myPatient = await _patientClient.GetPatientByUserIdAsync(currentUserId, cancellationToken);
            if (myPatient is null || myPatient.Id != appointment.PatientId)
            {
                throw new ForbiddenException("You can only view your own appointments.");
            }
        }
        else if (currentRole.Equals("Doctor", StringComparison.OrdinalIgnoreCase) && appointment.DoctorUserId != currentUserId)
        {
            throw new ForbiddenException("You can only view your own appointments.");
        }

        return MapToResponse(appointment);
    }

    public async Task<AppointmentResponseDto> CreateAsync(
        CreateAppointmentDto dto,
        int currentUserId,
        string currentRole,
        CancellationToken cancellationToken = default)
    {
        PatientLookupDto? patient;
        if (currentRole.Equals("Patient", StringComparison.OrdinalIgnoreCase))
        {
            patient = await _patientClient.GetPatientByUserIdAsync(currentUserId, cancellationToken)
                ?? throw new NotFoundException("No patient profile is linked to your account.");
        }
        else
        {
            if (dto.PatientId <= 0)
            {
                throw new ValidationException("Please select a valid patient.");
            }
            patient = await _patientClient.GetPatientByIdAsync(dto.PatientId, cancellationToken)
                ?? throw new NotFoundException($"Patient with ID {dto.PatientId} was not found in PatientService.");
        }

        if (patient.Status.Equals("Inactive", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationException("Cannot schedule appointments for an Inactive patient.");
        }

        var targetDoctorUserId = currentRole.Equals("Doctor", StringComparison.OrdinalIgnoreCase)
            ? currentUserId
            : dto.DoctorUserId;

        var doctor = await _identityClient.GetUserByIdAsync(targetDoctorUserId, cancellationToken)
            ?? throw new NotFoundException($"Doctor user with ID {targetDoctorUserId} was not found.");

        if (!doctor.IsActive || !doctor.Role.Equals("Doctor", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationException("Selected provider must be an active Doctor account.");
        }

        var duration = dto.DurationMinutes is >= 15 and <= 120 ? dto.DurationMinutes : 30;
        var endTime = dto.StartTime.AddMinutes(duration);
        if (endTime <= dto.StartTime)
        {
            throw new ValidationException("Appointment time must fit within the same calendar day.");
        }

        await EnsureDoctorSlotAvailableAsync(dto.DoctorUserId, dto.AppointmentDate, dto.StartTime, endTime, null, cancellationToken);

        var code = await _repository.GenerateNextCodeAsync(cancellationToken);
        var entity = new Appointment
        {
            AppointmentCode = code,
            PatientId = patient.Id,
            PatientCode = patient.PatientCode,
            PatientName = patient.FullName,
            DoctorUserId = doctor.Id,
            DoctorName = doctor.FullName,
            AppointmentDate = dto.AppointmentDate,
            StartTime = dto.StartTime,
            EndTime = endTime,
            VisitType = dto.VisitType.Trim(),
            Status = AppointmentStatus.Scheduled,
            Reason = dto.Reason.Trim(),
            Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim()
        };

        await _repository.AddAsync(entity, cancellationToken);
        return MapToResponse(entity);
    }

    public async Task<AppointmentResponseDto> RescheduleAsync(
        int id,
        RescheduleAppointmentDto dto,
        int currentUserId,
        string currentRole,
        CancellationToken cancellationToken = default)
    {
        var appointment = await _repository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Appointment with ID {id} was not found.");

        if (currentRole.Equals("Patient", StringComparison.OrdinalIgnoreCase))
        {
            var myPatient = await _patientClient.GetPatientByUserIdAsync(currentUserId, cancellationToken);
            if (myPatient is null || myPatient.Id != appointment.PatientId)
            {
                throw new ForbiddenException("You can only reschedule your own appointments.");
            }
        }
        else if (currentRole.Equals("Doctor", StringComparison.OrdinalIgnoreCase) && appointment.DoctorUserId != currentUserId)
        {
            throw new ForbiddenException("You can only reschedule your own appointments.");
        }

        if (appointment.Status is AppointmentStatus.Completed or AppointmentStatus.Cancelled)
        {
            throw new ConflictException($"Cannot reschedule a {appointment.Status} appointment.");
        }

        var duration = dto.DurationMinutes is >= 15 and <= 120 ? dto.DurationMinutes : 30;
        var endTime = dto.StartTime.AddMinutes(duration);
        if (endTime <= dto.StartTime)
        {
            throw new ValidationException("Appointment time must fit within the same calendar day.");
        }

        await EnsureDoctorSlotAvailableAsync(appointment.DoctorUserId, dto.AppointmentDate, dto.StartTime, endTime, appointment.Id, cancellationToken);

        appointment.AppointmentDate = dto.AppointmentDate;
        appointment.StartTime = dto.StartTime;
        appointment.EndTime = endTime;
        if (!string.IsNullOrWhiteSpace(dto.VisitType))
        {
            appointment.VisitType = dto.VisitType.Trim();
        }
        if (dto.Notes is not null)
        {
            appointment.Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim();
        }
        appointment.Status = AppointmentStatus.Scheduled;

        await _repository.UpdateAsync(appointment, cancellationToken);
        return MapToResponse(appointment);
    }

    public async Task<AppointmentResponseDto> UpdateStatusAsync(
        int id,
        UpdateAppointmentStatusDto dto,
        int currentUserId,
        string currentRole,
        CancellationToken cancellationToken = default)
    {
        var appointment = await _repository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Appointment with ID {id} was not found.");

        if (currentRole.Equals("Patient", StringComparison.OrdinalIgnoreCase))
        {
            var myPatient = await _patientClient.GetPatientByUserIdAsync(currentUserId, cancellationToken);
            if (myPatient is null || myPatient.Id != appointment.PatientId)
            {
                throw new ForbiddenException("You can only update your own appointments.");
            }

            if (dto.Status != AppointmentStatus.Cancelled)
            {
                throw new ForbiddenException("Patients may only cancel their own appointments.");
            }
        }
        else if (currentRole.Equals("Doctor", StringComparison.OrdinalIgnoreCase) && appointment.DoctorUserId != currentUserId)
        {
            throw new ForbiddenException("You can only update your own appointments.");
        }

        ValidateStatusTransition(appointment.Status, dto.Status);

        appointment.Status = dto.Status;
        if (dto.Status == AppointmentStatus.CheckedIn)
        {
            appointment.CheckedInAtUtc = DateTime.UtcNow;
        }
        else if (dto.Status == AppointmentStatus.Completed)
        {
            appointment.CompletedAtUtc = DateTime.UtcNow;
        }
        else if (dto.Status == AppointmentStatus.Cancelled)
        {
            appointment.CancelledReason = string.IsNullOrWhiteSpace(dto.CancelledReason)
                ? "Cancelled by user."
                : dto.CancelledReason.Trim();
        }

        await _repository.UpdateAsync(appointment, cancellationToken);
        return MapToResponse(appointment);
    }

    public async Task<List<DoctorSlotDto>> GetDoctorSlotsAsync(
        int doctorUserId,
        DateOnly date,
        CancellationToken cancellationToken = default)
    {
        var schedule = await _repository.GetScheduleForDayAsync(doctorUserId, date.DayOfWeek, cancellationToken);
        TimeOnly scheduleStart;
        TimeOnly scheduleEnd;
        int slotMinutes;

        if (schedule is not null)
        {
            if (!schedule.IsActive)
            {
                return new List<DoctorSlotDto>();
            }
            scheduleStart = schedule.StartTime;
            scheduleEnd = schedule.EndTime;
            slotMinutes = Math.Clamp(schedule.SlotDurationMinutes, 15, 60);
        }
        else
        {
            if (date.DayOfWeek == DayOfWeek.Sunday)
            {
                return new List<DoctorSlotDto>();
            }

            var doctor = await _identityClient.GetUserByIdAsync(doctorUserId, cancellationToken);
            if (doctor is null || !doctor.IsActive || !doctor.Role.Equals("Doctor", StringComparison.OrdinalIgnoreCase))
            {
                return new List<DoctorSlotDto>();
            }

            scheduleStart = new TimeOnly(9, 0);
            scheduleEnd = new TimeOnly(17, 0);
            slotMinutes = 30;
        }

        var existing = await _repository.GetForDoctorAndDateAsync(doctorUserId, date, null, cancellationToken);
        var activeBookings = existing
            .Where(a => a.Status is AppointmentStatus.Scheduled or AppointmentStatus.CheckedIn or AppointmentStatus.Completed)
            .ToList();

        var slots = new List<DoctorSlotDto>();
        var cursor = scheduleStart;

        while (cursor.AddMinutes(slotMinutes) <= scheduleEnd)
        {
            var slotEnd = cursor.AddMinutes(slotMinutes);
            var conflicts = activeBookings.Any(b => cursor < b.EndTime && slotEnd > b.StartTime);

            slots.Add(new DoctorSlotDto
            {
                StartTime = cursor,
                EndTime = slotEnd,
                IsAvailable = !conflicts
            });

            if (slotEnd <= cursor)
            {
                break;
            }
            cursor = slotEnd;
        }

        return slots;
    }

    public async Task<List<DoctorScheduleDto>> GetSchedulesAsync(int? doctorUserId = null, CancellationToken cancellationToken = default)
    {
        var items = await _repository.GetSchedulesAsync(doctorUserId, cancellationToken);
        return items.Select(s => new DoctorScheduleDto
        {
            Id = s.Id,
            DoctorUserId = s.DoctorUserId,
            DoctorName = s.DoctorName,
            DayOfWeek = s.DayOfWeek,
            StartTime = s.StartTime,
            EndTime = s.EndTime,
            SlotDurationMinutes = s.SlotDurationMinutes,
            IsActive = s.IsActive
        }).ToList();
    }

    public async Task<DoctorScheduleDto> UpsertScheduleAsync(
        UpsertDoctorScheduleDto dto,
        CancellationToken cancellationToken = default)
    {
        if (dto.EndTime <= dto.StartTime)
        {
            throw new ValidationException("Schedule end time must be later than start time.");
        }

        var doctor = await _identityClient.GetUserByIdAsync(dto.DoctorUserId, cancellationToken)
            ?? throw new NotFoundException($"Doctor user with ID {dto.DoctorUserId} was not found.");

        if (!doctor.Role.Equals("Doctor", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationException("Schedule can only be configured for a Doctor account.");
        }

        var schedule = new DoctorSchedule
        {
            DoctorUserId = doctor.Id,
            DoctorName = doctor.FullName,
            DayOfWeek = dto.DayOfWeek,
            StartTime = dto.StartTime,
            EndTime = dto.EndTime,
            SlotDurationMinutes = dto.SlotDurationMinutes,
            IsActive = dto.IsActive
        };

        await _repository.UpsertScheduleAsync(schedule, cancellationToken);
        return new DoctorScheduleDto
        {
            Id = schedule.Id,
            DoctorUserId = schedule.DoctorUserId,
            DoctorName = schedule.DoctorName,
            DayOfWeek = schedule.DayOfWeek,
            StartTime = schedule.StartTime,
            EndTime = schedule.EndTime,
            SlotDurationMinutes = schedule.SlotDurationMinutes,
            IsActive = schedule.IsActive
        };
    }

    public async Task<AppointmentMetricsDto> GetMetricsAsync(int? doctorUserId = null, CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        return await _repository.GetMetricsAsync(today, doctorUserId, cancellationToken);
    }

    public async Task<AppointmentResponseDto> GetInternalByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var appointment = await _repository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Appointment with ID {id} was not found.");
        return MapToResponse(appointment);
    }

    private async Task EnsureDoctorSlotAvailableAsync(
        int doctorUserId,
        DateOnly date,
        TimeOnly startTime,
        TimeOnly endTime,
        int? excludeAppointmentId,
        CancellationToken cancellationToken)
    {
        var sameDay = await _repository.GetForDoctorAndDateAsync(doctorUserId, date, excludeAppointmentId, cancellationToken);
        var conflict = sameDay.FirstOrDefault(a =>
            a.Status is AppointmentStatus.Scheduled or AppointmentStatus.CheckedIn or AppointmentStatus.Completed
            && startTime < a.EndTime
            && endTime > a.StartTime);

        if (conflict is not null)
        {
            throw new ConflictException(
                $"Dr. {conflict.DoctorName} already has an appointment ({conflict.AppointmentCode}) overlapping {startTime:HH:mm}–{endTime:HH:mm} on {date:yyyy-MM-dd}.");
        }
    }

    private static void ValidateStatusTransition(AppointmentStatus current, AppointmentStatus target)
    {
        if (current == target)
        {
            throw new ConflictException($"Appointment is already in '{current}' status.");
        }

        var valid = (current, target) switch
        {
            (AppointmentStatus.Scheduled, AppointmentStatus.CheckedIn) => true,
            (AppointmentStatus.Scheduled, AppointmentStatus.Completed) => true,
            (AppointmentStatus.Scheduled, AppointmentStatus.Cancelled) => true,
            (AppointmentStatus.Scheduled, AppointmentStatus.NoShow) => true,
            (AppointmentStatus.CheckedIn, AppointmentStatus.Completed) => true,
            (AppointmentStatus.CheckedIn, AppointmentStatus.Cancelled) => true,
            _ => false
        };

        if (!valid)
        {
            throw new ConflictException($"Cannot transition appointment from '{current}' to '{target}'.");
        }
    }

    private static AppointmentResponseDto MapToResponse(Appointment a) => new()
    {
        Id = a.Id,
        AppointmentCode = a.AppointmentCode,
        PatientId = a.PatientId,
        PatientCode = a.PatientCode,
        PatientName = a.PatientName,
        DoctorUserId = a.DoctorUserId,
        DoctorName = a.DoctorName,
        AppointmentDate = a.AppointmentDate,
        StartTime = a.StartTime,
        EndTime = a.EndTime,
        VisitType = a.VisitType,
        Status = a.Status.ToString(),
        Reason = a.Reason,
        Notes = a.Notes,
        CheckedInAtUtc = a.CheckedInAtUtc,
        CompletedAtUtc = a.CompletedAtUtc,
        CancelledReason = a.CancelledReason,
        CreatedAt = a.CreatedAt
    };
}
