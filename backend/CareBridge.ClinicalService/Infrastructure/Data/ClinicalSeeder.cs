using CareBridge.ClinicalService.Application.Interfaces;
using CareBridge.ClinicalService.Domain.Entities;
using CareBridge.ClinicalService.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CareBridge.ClinicalService.Infrastructure.Data;

public static class ClinicalSeeder
{
    public static async Task SeedAsync(
        ClinicalDbContext context,
        IIdentityInternalClient identityClient,
        IPatientInternalClient patientClient,
        CancellationToken cancellationToken = default)
    {
        if (await context.Encounters.AnyAsync(cancellationToken))
        {
            return;
        }

        var doctors = await identityClient.GetUsersByRoleAsync("Doctor", cancellationToken);
        var doctor = doctors.FirstOrDefault();
        if (doctor is null)
        {
            return;
        }

        var nurses = await identityClient.GetUsersByRoleAsync("Nurse", cancellationToken);
        var nurse = nurses.FirstOrDefault() ?? doctor;

        var patientUsers = await identityClient.GetUsersByRoleAsync("Patient", cancellationToken);
        PatientLookupDto? olivia = null;
        if (patientUsers.Count > 0)
        {
            olivia = await patientClient.GetPatientByUserIdAsync(patientUsers[0].Id, cancellationToken);
        }
        var p1 = olivia ?? await patientClient.GetPatientByIdAsync(1, cancellationToken);
        if (p1 is null)
        {
            return;
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var year = DateTime.UtcNow.Year;

        var signedEncounter = new Encounter
        {
            EncounterCode = $"ENC-{year}-0001",
            PatientId = p1.Id,
            PatientCode = p1.PatientCode,
            PatientName = p1.FullName,
            ProviderUserId = doctor.Id,
            ProviderName = doctor.FullName,
            VisitType = "Annual wellness",
            EncounterDate = today.AddDays(-5),
            Status = EncounterStatus.Completed,
            ChiefComplaint = "Annual preventive checkup and cholesterol management"
        };

        var draftEncounter = new Encounter
        {
            EncounterCode = $"ENC-{year}-0002",
            PatientId = p1.Id,
            PatientCode = p1.PatientCode,
            PatientName = p1.FullName,
            ProviderUserId = doctor.Id,
            ProviderName = doctor.FullName,
            VisitType = "Follow-up",
            EncounterDate = today,
            Status = EncounterStatus.Roomed,
            ChiefComplaint = "Follow-up blood pressure monitoring"
        };

        context.Encounters.AddRange(signedEncounter, draftEncounter);
        await context.SaveChangesAsync(cancellationToken);

        context.Vitals.AddRange(
            new Vital
            {
                EncounterId = signedEncounter.Id,
                BloodPressure = "122/78",
                HeartRate = 72,
                TemperatureF = 98.4m,
                RespiratoryRate = 16,
                Spo2Percent = 99,
                HeightCm = 168m,
                WeightKg = 64m,
                RecordedByUserId = nurse.Id,
                RecordedByName = nurse.FullName,
                RecordedAtUtc = DateTime.UtcNow.AddDays(-5)
            },
            new Vital
            {
                EncounterId = draftEncounter.Id,
                BloodPressure = "118/76",
                HeartRate = 70,
                TemperatureF = 98.6m,
                RespiratoryRate = 16,
                Spo2Percent = 98,
                HeightCm = 168m,
                WeightKg = 64m,
                RecordedByUserId = nurse.Id,
                RecordedByName = nurse.FullName,
                RecordedAtUtc = DateTime.UtcNow
            });

        context.SoapNotes.AddRange(
            new SoapNote
            {
                EncounterId = signedEncounter.Id,
                Subjective = "Patient presents for routine annual preventive exam. Reports good energy and adherence to daily walking routine.",
                Objective = "BP 122/78 mmHg, HR 72 bpm, Temp 98.4 F, SpO2 99%. Cardiovascular and respiratory exams unremarkable.",
                Assessment = "1. Routine adult preventive health examination.\n2. Mild hyperlipidemia, well controlled.",
                Plan = "Continue Atorvastatin 20 mg once daily at bedtime. Repeat fasting lipid panel in 6 months.",
                AllergiesReviewed = "No known allergies",
                MedicationReconciliation = "Completed",
                FollowUpTimeframe = "6 months",
                VisitDisposition = "Home",
                Status = SoapNoteStatus.Signed,
                IsLocked = true,
                SignedByUserId = doctor.Id,
                SignedByName = doctor.FullName,
                SignedAtUtc = DateTime.UtcNow.AddDays(-5)
            },
            new SoapNote
            {
                EncounterId = draftEncounter.Id,
                Subjective = "Patient returns for routine blood pressure check. No dizziness or headache reported.",
                Objective = "BP 118/76 mmHg, HR 70 bpm, SpO2 98%.",
                Assessment = "Blood pressure well controlled on current regimen.",
                Plan = "Review home log and finalize maintenance plan.",
                AllergiesReviewed = "No known allergies",
                MedicationReconciliation = "Completed",
                FollowUpTimeframe = "3 months",
                VisitDisposition = "Home",
                Status = SoapNoteStatus.Draft,
                IsLocked = false
            });

        context.Prescriptions.Add(new Prescription
        {
            PrescriptionCode = $"RX-{year}-0001",
            PatientId = p1.Id,
            PatientCode = p1.PatientCode,
            PatientName = p1.FullName,
            EncounterId = signedEncounter.Id,
            MedicationName = "Atorvastatin 20 mg",
            Dosage = "20 mg",
            Directions = "Take 1 tablet by mouth once daily at bedtime",
            Frequency = "Once daily",
            Duration = "90 days",
            PharmacyName = "CVS Pharmacy",
            Status = PrescriptionStatus.Sent,
            PrescribedByUserId = doctor.Id,
            PrescribedByName = doctor.FullName,
            PrescribedAtUtc = DateTime.UtcNow.AddDays(-5)
        });

        await context.SaveChangesAsync(cancellationToken);
    }
}
