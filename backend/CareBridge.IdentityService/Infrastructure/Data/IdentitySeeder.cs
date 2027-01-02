using CareBridge.IdentityService.Application.Interfaces;
using CareBridge.IdentityService.Domain.Entities;
using CareBridge.IdentityService.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CareBridge.IdentityService.Infrastructure.Data;

public static class IdentitySeeder
{
    public static async Task SeedAsync(
        IdentityDbContext context,
        IPasswordHasher passwordHasher,
        CancellationToken cancellationToken = default)
    {
        const string ensureAuthTablesSql = """
            IF SCHEMA_ID(N'auth') IS NULL EXEC(N'CREATE SCHEMA [auth]');
            IF OBJECT_ID(N'[auth].[AuditLogs]', N'U') IS NULL
            BEGIN
                CREATE TABLE [auth].[AuditLogs] (
                    [Id] int NOT NULL IDENTITY,
                    [ActorUserId] int NULL,
                    [ActorUsername] nvarchar(100) NULL,
                    [ActorRole] nvarchar(50) NULL,
                    [Action] nvarchar(80) NOT NULL,
                    [EntityType] nvarchar(80) NOT NULL,
                    [EntityId] nvarchar(60) NULL,
                    [Details] nvarchar(500) NULL,
                    [IpAddress] nvarchar(64) NULL,
                    [CreatedAt] datetime2 NOT NULL,
                    [UpdatedAt] datetime2 NOT NULL,
                    CONSTRAINT [PK_AuditLogs] PRIMARY KEY ([Id])
                );
                CREATE INDEX [IX_AuditLogs_Action] ON [auth].[AuditLogs] ([Action]);
                CREATE INDEX [IX_AuditLogs_CreatedAt] ON [auth].[AuditLogs] ([CreatedAt]);
            END
            IF OBJECT_ID(N'[auth].[PracticeSettings]', N'U') IS NULL
            BEGIN
                CREATE TABLE [auth].[PracticeSettings] (
                    [Id] int NOT NULL IDENTITY,
                    [PracticeName] nvarchar(150) NOT NULL,
                    [Specialty] nvarchar(120) NOT NULL,
                    [Phone] nvarchar(30) NULL,
                    [Email] nvarchar(150) NULL,
                    [Address] nvarchar(250) NULL,
                    [City] nvarchar(100) NULL,
                    [State] nvarchar(100) NULL,
                    [PostalCode] nvarchar(20) NULL,
                    [Country] nvarchar(100) NOT NULL,
                    [TimeZone] nvarchar(100) NOT NULL,
                    [ClinicalInteropStatus] nvarchar(100) NOT NULL,
                    [ClearinghouseStatus] nvarchar(100) NOT NULL,
                    [IsActive] bit NOT NULL,
                    [CreatedAt] datetime2 NOT NULL,
                    [UpdatedAt] datetime2 NOT NULL,
                    CONSTRAINT [PK_PracticeSettings] PRIMARY KEY ([Id])
                );
            END
            """;

        await context.Database.ExecuteSqlRawAsync(ensureAuthTablesSql, cancellationToken);

        var roleDefinitions = new (UserRole EnumRole, string Description)[]
        {
            (UserRole.Doctor, "Doctor access for assigned patients, appointments, encounters, SOAP notes, and prescriptions."),
            (UserRole.Patient, "Patient portal access for own profile, appointments, prescriptions, and signed visit summaries."),
            (UserRole.Admin, "Administrator access for users, practice settings, reports, healthcare oversight, and HRMS."),
            (UserRole.FrontDesk, "Front Desk staff responsible for patient registration, demographics, appointments, and pre-authorization."),
            (UserRole.Nurse, "Registered Nurse access for assigned patients, vitals, and clinical workflow assistance."),
            (UserRole.BillingStaff, "Billing Staff access for insurance claims, payments, denials, and pre-authorization review.")
        };

        var existingRoles = await context.Roles.ToListAsync(cancellationToken);
        foreach (var (enumRole, description) in roleDefinitions)
        {
            var roleName = enumRole.ToString();
            var existing = existingRoles.FirstOrDefault(r => r.Name.Equals(roleName, StringComparison.OrdinalIgnoreCase));
            if (existing is null)
            {
                context.Roles.Add(new Role { Name = roleName, Description = description });
            }
            else if (existing.Description.Contains("placeholder", StringComparison.OrdinalIgnoreCase))
            {
                existing.Description = description;
            }
        }
        await context.SaveChangesAsync(cancellationToken);

        var rolesByName = await context.Roles
            .AsNoTracking()
            .ToDictionaryAsync(r => r.Name, r => r.Id, StringComparer.OrdinalIgnoreCase, cancellationToken);

        await EnsureSeedUserAsync(context, passwordHasher, "frontdesk", "Sarah Jenkins", "frontdesk@healthcare.local", "FrontDesk@123", rolesByName[UserRole.FrontDesk.ToString()], cancellationToken);
        await EnsureSeedUserAsync(context, passwordHasher, "admin", "Dr. Anita Sharma", "admin@healthcare.local", Environment.GetEnvironmentVariable("DEV_ADMIN_PASSWORD") ?? "Admin@123", rolesByName[UserRole.Admin.ToString()], cancellationToken);
        await EnsureSeedUserAsync(context, passwordHasher, "doctor", "Dr. Jordan Wilson", "doctor@healthcare.local", Environment.GetEnvironmentVariable("DEV_DOCTOR_PASSWORD") ?? "Doctor@123", rolesByName[UserRole.Doctor.ToString()], cancellationToken);
        await EnsureSeedUserAsync(context, passwordHasher, "nurse", "Alex Morgan, RN", "nurse@healthcare.local", Environment.GetEnvironmentVariable("DEV_NURSE_PASSWORD") ?? "Nurse@123", rolesByName[UserRole.Nurse.ToString()], cancellationToken);
        await EnsureSeedUserAsync(context, passwordHasher, "billing", "Casey Brooks", "billing@healthcare.local", Environment.GetEnvironmentVariable("DEV_BILLING_PASSWORD") ?? "Billing@123", rolesByName[UserRole.BillingStaff.ToString()], cancellationToken);
        await EnsureSeedUserAsync(context, passwordHasher, "patient", "Olivia Martinez", "patient@healthcare.local", Environment.GetEnvironmentVariable("DEV_PATIENT_PASSWORD") ?? "Patient@123", rolesByName[UserRole.Patient.ToString()], cancellationToken);
        await EnsureSeedUserAsync(context, passwordHasher, "gaurav.mehra", "Gaurav Mehra", "gauravmehra26337@gmail.com", Environment.GetEnvironmentVariable("DEV_DOCTOR_PASSWORD") ?? "Doctor@123", rolesByName[UserRole.Doctor.ToString()], cancellationToken);
        await EnsureSeedUserAsync(context, passwordHasher, "rahul.verma", "Rahul Verma", "rahul.verma.test@example.test", Environment.GetEnvironmentVariable("DEV_NURSE_PASSWORD") ?? "Nurse@123", rolesByName[UserRole.Nurse.ToString()], cancellationToken);

        if (!await context.PracticeSettings.AnyAsync(cancellationToken))
        {
            context.PracticeSettings.Add(new PracticeSetting());
            await context.SaveChangesAsync(cancellationToken);
        }
    }

    private static async Task EnsureSeedUserAsync(
        IdentityDbContext context,
        IPasswordHasher passwordHasher,
        string username,
        string fullName,
        string email,
        string password,
        int roleId,
        CancellationToken cancellationToken)
    {
        if (await context.Users.AnyAsync(u => u.Username == username || u.Email == email, cancellationToken))
        {
            return;
        }

        context.Users.Add(new User
        {
            FullName = fullName,
            Username = username,
            Email = email,
            PasswordHash = passwordHasher.HashPassword(password),
            RoleId = roleId,
            IsActive = true
        });
        await context.SaveChangesAsync(cancellationToken);
    }
}
