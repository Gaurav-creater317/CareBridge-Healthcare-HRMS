using CareBridge.BillingService.Application.Interfaces;
using CareBridge.BillingService.Domain.Entities;
using CareBridge.BillingService.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CareBridge.BillingService.Infrastructure.Data;

public static class BillingSeeder
{
    public static async Task SeedAsync(
        BillingDbContext context,
        IPatientInternalClient patientClient,
        CancellationToken cancellationToken = default)
    {
        if (await context.Claims.AnyAsync(cancellationToken))
        {
            return;
        }

        var p1 = await patientClient.GetPatientByIdAsync(1, cancellationToken);
        var p2 = await patientClient.GetPatientByIdAsync(2, cancellationToken) ?? p1;
        if (p1 is null)
        {
            return;
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var year = DateTime.UtcNow.Year;

        var paidClaim = new Claim
        {
            ClaimNumber = $"CLM-{year}-0001",
            PatientId = p1.Id,
            PatientCode = p1.PatientCode,
            PatientName = p1.FullName,
            PayerName = "Aetna",
            ServiceDate = today.AddDays(-5),
            BilledAmount = 285.00m,
            PaidAmount = 285.00m,
            Status = ClaimStatus.Paid,
            SubmittedByUserId = 1,
            Payments = new List<Payment>
            {
                new()
                {
                    Amount = 285.00m,
                    PaymentDate = today.AddDays(-2),
                    Method = PaymentMethod.InsurancePayer,
                    ReferenceNumber = "EFT-884012",
                    RecordedByUserId = 1
                }
            }
        };

        var submittedClaim = new Claim
        {
            ClaimNumber = $"CLM-{year}-0002",
            PatientId = p2?.Id ?? p1.Id,
            PatientCode = p2?.PatientCode ?? p1.PatientCode,
            PatientName = p2?.FullName ?? p1.FullName,
            PayerName = "UnitedHealthcare",
            ServiceDate = today.AddDays(-2),
            BilledAmount = 190.00m,
            PaidAmount = 0m,
            Status = ClaimStatus.Submitted,
            SubmittedByUserId = 1
        };

        var deniedClaim = new Claim
        {
            ClaimNumber = $"CLM-{year}-0003",
            PatientId = p1.Id,
            PatientCode = p1.PatientCode,
            PatientName = p1.FullName,
            PayerName = "Blue Cross Blue Shield",
            ServiceDate = today.AddDays(-7),
            BilledAmount = 420.00m,
            PaidAmount = 0m,
            Status = ClaimStatus.Denied,
            DenialReason = "Prior authorization reference missing for diagnostic imaging",
            SubmittedByUserId = 1
        };

        context.Claims.AddRange(paidClaim, submittedClaim, deniedClaim);
        await context.SaveChangesAsync(cancellationToken);
    }
}
