using CareBridge.AppointmentService.Application.DTOs;
using CareBridge.AppointmentService.Application.Interfaces;
using CareBridge.AppointmentService.Domain.Entities;
using CareBridge.AppointmentService.Domain.Enums;
using CareBridge.AppointmentService.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CareBridge.AppointmentService.Infrastructure.Repositories;

public class AppointmentRepository : IAppointmentRepository
{
    private readonly AppointmentDbContext _context;

    public AppointmentRepository(AppointmentDbContext context)
    {
        _context = context;
    }

    public async Task<Appointment?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _context.Appointments.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
    }

    public async Task<(List<Appointment> Items, int TotalCount)> GetPagedAsync(
        int page,
        int pageSize,
        DateOnly? date,
        AppointmentStatus? status,
        int? doctorUserId,
        int? patientId,
        string? search,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Appointments.AsNoTracking().AsQueryable();

        if (date.HasValue)
        {
            query = query.Where(a => a.AppointmentDate == date.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(a => a.Status == status.Value);
        }

        if (doctorUserId.HasValue)
        {
            query = query.Where(a => a.DoctorUserId == doctorUserId.Value);
        }

        if (patientId.HasValue)
        {
            query = query.Where(a => a.PatientId == patientId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(a =>
                a.AppointmentCode.ToLower().Contains(term) ||
                a.PatientCode.ToLower().Contains(term) ||
                a.PatientName.ToLower().Contains(term) ||
                a.DoctorName.ToLower().Contains(term) ||
                a.Reason.ToLower().Contains(term));
        }

        var ordered = query
            .OrderByDescending(a => a.AppointmentDate)
            .ThenBy(a => a.StartTime);

        var totalCount = await ordered.CountAsync(cancellationToken);
        var items = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<List<Appointment>> GetForDoctorAndDateAsync(
        int doctorUserId,
        DateOnly date,
        int? excludeAppointmentId = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Appointments
            .AsNoTracking()
            .Where(a => a.DoctorUserId == doctorUserId && a.AppointmentDate == date);

        if (excludeAppointmentId.HasValue)
        {
            query = query.Where(a => a.Id != excludeAppointmentId.Value);
        }

        return await query.OrderBy(a => a.StartTime).ToListAsync(cancellationToken);
    }

    public async Task<string> GenerateNextCodeAsync(CancellationToken cancellationToken = default)
    {
        var year = DateTime.UtcNow.Year;
        var prefix = $"APT-{year}-";

        var latestCode = await _context.Appointments
            .AsNoTracking()
            .Where(a => a.AppointmentCode.StartsWith(prefix))
            .OrderByDescending(a => a.Id)
            .Select(a => a.AppointmentCode)
            .FirstOrDefaultAsync(cancellationToken);

        var nextSeq = 1;
        if (!string.IsNullOrWhiteSpace(latestCode) && int.TryParse(latestCode[prefix.Length..], out var parsed))
        {
            nextSeq = parsed + 1;
        }

        return $"{prefix}{nextSeq:D4}";
    }

    public async Task AddAsync(Appointment appointment, CancellationToken cancellationToken = default)
    {
        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Appointment appointment, CancellationToken cancellationToken = default)
    {
        _context.Appointments.Update(appointment);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<DoctorSchedule>> GetSchedulesAsync(int? doctorUserId = null, CancellationToken cancellationToken = default)
    {
        var query = _context.DoctorSchedules.AsNoTracking().AsQueryable();
        if (doctorUserId.HasValue)
        {
            query = query.Where(s => s.DoctorUserId == doctorUserId.Value);
        }
        return await query.OrderBy(s => s.DoctorName).ThenBy(s => s.DayOfWeek).ToListAsync(cancellationToken);
    }

    public async Task<DoctorSchedule?> GetScheduleForDayAsync(int doctorUserId, DayOfWeek day, CancellationToken cancellationToken = default)
    {
        return await _context.DoctorSchedules
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.DoctorUserId == doctorUserId && s.DayOfWeek == day, cancellationToken);
    }

    public async Task UpsertScheduleAsync(DoctorSchedule schedule, CancellationToken cancellationToken = default)
    {
        var existing = await _context.DoctorSchedules
            .FirstOrDefaultAsync(s => s.DoctorUserId == schedule.DoctorUserId && s.DayOfWeek == schedule.DayOfWeek, cancellationToken);

        if (existing is null)
        {
            _context.DoctorSchedules.Add(schedule);
            await _context.SaveChangesAsync(cancellationToken);
            return;
        }

        existing.DoctorName = schedule.DoctorName;
        existing.StartTime = schedule.StartTime;
        existing.EndTime = schedule.EndTime;
        existing.SlotDurationMinutes = schedule.SlotDurationMinutes;
        existing.IsActive = schedule.IsActive;
        await _context.SaveChangesAsync(cancellationToken);
        schedule.Id = existing.Id;
    }

    public async Task<AppointmentMetricsDto> GetMetricsAsync(DateOnly today, int? doctorUserId = null, CancellationToken cancellationToken = default)
    {
        var weekStart = today.AddDays(-6);
        var baseQuery = _context.Appointments.AsNoTracking().AsQueryable();
        if (doctorUserId.HasValue)
        {
            baseQuery = baseQuery.Where(a => a.DoctorUserId == doctorUserId.Value);
        }

        var total = await baseQuery.CountAsync(cancellationToken);
        var todayList = await baseQuery
            .Where(a => a.AppointmentDate == today)
            .Select(a => a.Status)
            .ToListAsync(cancellationToken);

        var cancelled = await baseQuery.CountAsync(a => a.Status == AppointmentStatus.Cancelled, cancellationToken);
        var recentDates = await baseQuery
            .Where(a => a.AppointmentDate >= weekStart && a.AppointmentDate <= today)
            .Select(a => a.AppointmentDate)
            .ToListAsync(cancellationToken);

        var trend = new List<DailyVisitPointDto>();
        for (var d = weekStart; d <= today; d = d.AddDays(1))
        {
            trend.Add(new DailyVisitPointDto
            {
                DateLabel = d.ToString("MMM dd"),
                Count = recentDates.Count(x => x == d)
            });
        }

        return new AppointmentMetricsDto
        {
            TotalAppointments = total,
            TodayAppointments = todayList.Count,
            ScheduledToday = todayList.Count(s => s == AppointmentStatus.Scheduled),
            CheckedInToday = todayList.Count(s => s == AppointmentStatus.CheckedIn),
            CompletedToday = todayList.Count(s => s == AppointmentStatus.Completed),
            CancelledCount = cancelled,
            WeeklyTrend = trend
        };
    }
}
