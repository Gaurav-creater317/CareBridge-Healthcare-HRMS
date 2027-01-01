using CareBridge.PatientService.Application.Interfaces;
using CareBridge.PatientService.Domain.Entities;
using CareBridge.PatientService.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CareBridge.PatientService.Infrastructure.Data;

public static class PatientSchemaInitializer
{
    public static async Task InitializeAsync(
        PatientDbContext context,
        IIdentityInternalClient identityClient,
        CancellationToken cancellationToken = default)
    {
        await context.Database.ExecuteSqlRawAsync("""
            IF COL_LENGTH('dbo.Patients', 'Status') IS NULL
                ALTER TABLE [dbo].[Patients] ADD [Status] nvarchar(20) NOT NULL CONSTRAINT [DF_Patients_Status] DEFAULT N'Active';
            """, cancellationToken);

        await context.Database.ExecuteSqlRawAsync("""
            IF COL_LENGTH('dbo.Patients', 'UserId') IS NULL
                ALTER TABLE [dbo].[Patients] ADD [UserId] int NULL;
            """, cancellationToken);

        await context.Database.ExecuteSqlRawAsync("""
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Patients_UserId' AND object_id = OBJECT_ID('dbo.Patients'))
                CREATE UNIQUE INDEX [IX_Patients_UserId] ON [dbo].[Patients] ([UserId]) WHERE [UserId] IS NOT NULL;
            """, cancellationToken);

        var portalEmail = "olivia.martinez@example.test";
        if (!await context.Patients.AnyAsync(p => p.Email == portalEmail, cancellationToken))
        {
            int? linkedUserId = null;
            var portalUser = await identityClient.GetUserByUsernameAsync("patient", cancellationToken);
            if (portalUser is not null && portalUser.IsActive)
            {
                var alreadyBound = await context.Patients.AnyAsync(p => p.UserId == portalUser.Id, cancellationToken);
                if (!alreadyBound)
                {
                    linkedUserId = portalUser.Id;
                }
            }

            var prefix = $"PAT-{DateTime.UtcNow.Year}-";
            var latestCode = await context.Patients
                .AsNoTracking()
                .Where(p => p.PatientCode.StartsWith(prefix))
                .OrderByDescending(p => p.Id)
                .Select(p => p.PatientCode)
                .FirstOrDefaultAsync(cancellationToken);

            var nextSeq = 1;
            if (!string.IsNullOrWhiteSpace(latestCode) && int.TryParse(latestCode[prefix.Length..], out var parsed))
            {
                nextSeq = parsed + 1;
            }

            var olivia = new Patient
            {
                PatientCode = $"{prefix}{nextSeq:D4}",
                FirstName = "Olivia",
                LastName = "Martinez",
                DateOfBirth = new DateOnly(1987, 4, 12),
                Gender = Gender.Female,
                PhoneNumber = "555-0164",
                Email = portalEmail,
                Address = "318 Oakview Lane",
                City = "Austin",
                State = "TX",
                PostalCode = "78704",
                BloodGroup = "A+",
                EmergencyContactName = "Daniel Martinez",
                EmergencyContactNumber = "555-0165",
                Status = PatientStatus.FollowUp,
                UserId = linkedUserId
            };

            context.Patients.Add(olivia);
            await context.SaveChangesAsync(cancellationToken);

            context.InsuranceDetails.Add(new InsuranceDetail
            {
                PatientId = olivia.Id,
                InsuranceProvider = "Aetna",
                PolicyNumber = "AET-884210",
                PolicyHolderName = "Olivia Martinez"
            });
            await context.SaveChangesAsync(cancellationToken);
        }
    }
}
