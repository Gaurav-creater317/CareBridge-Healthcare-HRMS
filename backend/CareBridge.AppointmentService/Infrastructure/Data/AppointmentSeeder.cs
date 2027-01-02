using CareBridge.AppointmentService.Application.Interfaces;
using CareBridge.AppointmentService.Domain.Entities;
using CareBridge.AppointmentService.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CareBridge.AppointmentService.Infrastructure.Data;

public static class AppointmentSeeder
{
    public static async Task SeedAsync(
        AppointmentDbContext context,
        IIdentityInternalClient identityClient,
        IPatientInternalClient patientClient,
        CancellationToken cancellationToken = default)
    {
        var doctors = await identityClient.GetUsersByRoleAsync("Doctor", cancellationToken);
        var existingDoctorIds = await context.DoctorSchedules
            .AsNoTracking()
            .Select(s => s.DoctorUserId)
            .Distinct()
            .ToListAsync(cancellationToken);

        var addedSchedules = false;
        foreach (var doc in doctors)
        {
            if (existingDoctorIds.Contains(doc.Id))
            {
                continue;
            }

            foreach (var day in new[]
            {
                DayOfWeek.Monday,
                DayOfWeek.Tuesday,
                DayOfWeek.Wednesday,
                DayOfWeek.Thursday,
                DayOfWeek.Friday,
                DayOfWeek.Saturday
            })
            {
                context.DoctorSchedules.Add(new DoctorSchedule
                {
                    DoctorUserId = doc.Id,
                    DoctorName = doc.FullName,
                    DayOfWeek = day,
                    StartTime = new TimeOnly(9, 0),
                    EndTime = new TimeOnly(17, 0),
                    SlotDurationMinutes = 30,
                    IsActive = true
                });
            }
            addedSchedules = true;
        }

        if (addedSchedules)
        {
            await context.SaveChangesAsync(cancellationToken);
        }

        if (!await context.Appointments.AnyAsync(cancellationToken))
        {
            var primaryDoc = doctors.FirstOrDefault();
            if (primaryDoc is null)
            {
                return;
            }

            var patientPortalUser = await identityClient.GetUsersByRoleAsync("Patient", cancellationToken);
            PatientLookupDto? olivia = null;
            if (patientPortalUser.Count > 0)
            {
                olivia = await patientClient.GetPatientByUserIdAsync(patientPortalUser[0].Id, cancellationToken);
            }

            var p1 = olivia ?? await patientClient.GetPatientByIdAsync(1, cancellationToken);
            var p2 = await patientClient.GetPatientByIdAsync(1, cancellationToken);

            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var year = DateTime.UtcNow.Year;
            var seedList = new List<Appointment>();

            if (p1 is not null)
            {
                seedList.Add(new Appointment
                {
                    AppointmentCode = $"APT-{year}-0001",
                    PatientId = p1.Id,
                    PatientCode = p1.PatientCode,
                    PatientName = p1.FullName,
                    DoctorUserId = primaryDoc.Id,
                    DoctorName = primaryDoc.FullName,
                    AppointmentDate = today,
                    StartTime = new TimeOnly(9, 30),
                    EndTime = new TimeOnly(10, 0),
                    VisitType = "Annual wellness",
                    Status = AppointmentStatus.CheckedIn,
                    Reason = "Annual preventive checkup and lab review",
                    CheckedInAtUtc = DateTime.UtcNow
                });
                seedList.Add(new Appointment
                {
                    AppointmentCode = $"APT-{year}-0002",
                    PatientId = p1.Id,
                    PatientCode = p1.PatientCode,
                    PatientName = p1.FullName,
                    DoctorUserId = primaryDoc.Id,
                    DoctorName = primaryDoc.FullName,
                    AppointmentDate = today.AddDays(3),
                    StartTime = new TimeOnly(11, 0),
                    EndTime = new TimeOnly(11, 30),
                    VisitType = "Follow-up",
                    Status = AppointmentStatus.Scheduled,
                    Reason = "Follow-up blood pressure check"
                });
            }

            if (p2 is not null && (p1 is null || p2.Id != p1.Id))
            {
                seedList.Add(new Appointment
                {
                    AppointmentCode = $"APT-{year}-0003",
                    PatientId = p2.Id,
                    PatientCode = p2.PatientCode,
                    PatientName = p2.FullName,
                    DoctorUserId = primaryDoc.Id,
                    DoctorName = primaryDoc.FullName,
                    AppointmentDate = today,
                    StartTime = new TimeOnly(10, 30),
                    EndTime = new TimeOnly(11, 0),
                    VisitType = "Office visit",
                    Status = AppointmentStatus.Scheduled,
                    Reason = "Routine primary care consultation"
                });
            }

            if (seedList.Count > 0)
            {
                context.Appointments.AddRange(seedList);
                await context.SaveChangesAsync(cancellationToken);
            }
        }
    }
}
