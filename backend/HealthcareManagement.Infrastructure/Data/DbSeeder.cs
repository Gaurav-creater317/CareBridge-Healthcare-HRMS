using HealthcareManagement.Application.Interfaces;
using HealthcareManagement.Domain.Entities;
using HealthcareManagement.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace HealthcareManagement.Infrastructure.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(
        ApplicationDbContext context,
        IPasswordHasher passwordHasher,
        CancellationToken cancellationToken = default)
    {
        var roleDefinitions = new (UserRole EnumRole, string Description)[]
        {
            (UserRole.Doctor, "Doctor role placeholder for future clinical modules."),
            (UserRole.Patient, "Patient role placeholder for future patient portal modules."),
            (UserRole.Admin, "Administrator role placeholder for future system administration modules."),
            (UserRole.FrontDesk, "Front Desk staff responsible for patient registration, demographics, and pre-authorization.")
        };

        var existingRoles = await context.Roles.ToListAsync(cancellationToken);
        foreach (var (enumRole, description) in roleDefinitions)
        {
            var roleName = enumRole.ToString();
            if (!existingRoles.Any(r => r.Name.Equals(roleName, StringComparison.OrdinalIgnoreCase)))
            {
                context.Roles.Add(new Role
                {
                    Name = roleName,
                    Description = description
                });
            }
        }
        await context.SaveChangesAsync(cancellationToken);

        var frontDeskRole = await context.Roles
            .FirstAsync(r => r.Name == UserRole.FrontDesk.ToString(), cancellationToken);

        if (!await context.Users.AnyAsync(u => u.Username == "frontdesk", cancellationToken))
        {
            context.Users.Add(new User
            {
                FullName = "Sarah Jenkins",
                Username = "frontdesk",
                Email = "frontdesk@healthcare.local",
                PasswordHash = passwordHasher.HashPassword("FrontDesk@123"),
                RoleId = frontDeskRole.Id,
                IsActive = true
            });
            await context.SaveChangesAsync(cancellationToken);
        }

        var adminRole = await context.Roles
            .FirstAsync(r => r.Name == UserRole.Admin.ToString(), cancellationToken);

        if (!await context.Users.AnyAsync(u => u.Username == "admin", cancellationToken))
        {
            var devAdminPassword = Environment.GetEnvironmentVariable("DEV_ADMIN_PASSWORD") ?? "Admin@123";
            context.Users.Add(new User
            {
                FullName = "Dr. Anita Sharma",
                Username = "admin",
                Email = "admin@healthcare.local",
                PasswordHash = passwordHasher.HashPassword(devAdminPassword),
                RoleId = adminRole.Id,
                IsActive = true
            });
            await context.SaveChangesAsync(cancellationToken);
        }

        if (!await context.Departments.AnyAsync(cancellationToken))
        {
            var defaultDepartments = new List<Department>
            {
                new() { Name = "Medical", Description = "Doctors, consultants, and clinical residents", IsActive = true },
                new() { Name = "Nursing", Description = "Nursing supervisors and staff nurses", IsActive = true },
                new() { Name = "Pharmacy", Description = "Hospital pharmacy and dispensing staff", IsActive = true },
                new() { Name = "Laboratory", Description = "Pathology and diagnostic lab technicians", IsActive = true },
                new() { Name = "Radiology", Description = "Imaging and radiography specialists", IsActive = true },
                new() { Name = "Admin", Description = "HR, finance, and hospital administration", IsActive = true },
                new() { Name = "Support", Description = "Ward attendants and facility support staff", IsActive = true }
            };

            context.Departments.AddRange(defaultDepartments);
            await context.SaveChangesAsync(cancellationToken);
        }

        if (!await context.SalaryConfigurations.AnyAsync(cancellationToken))
        {
            context.SalaryConfigurations.Add(new SalaryConfiguration());
            await context.SaveChangesAsync(cancellationToken);
        }

        if (!await context.Patients.AnyAsync(cancellationToken))
        {
            var year = DateTime.UtcNow.Year;
            var samplePatients = new List<Patient>
            {
                new()
                {
                    PatientCode = $"PAT-{year}-0001",
                    FirstName = "Maya",
                    LastName = "Lin",
                    DateOfBirth = new DateOnly(1992, 4, 18),
                    Gender = Gender.Female,
                    PhoneNumber = "555-0142",
                    Email = "maya.lin.sample@example.test",
                    Address = "412 Maple Grove Ave",
                    City = "Austin",
                    State = "TX",
                    PostalCode = "78701",
                    BloodGroup = "O+",
                    EmergencyContactName = "David Lin",
                    EmergencyContactNumber = "555-0143"
                },
                new()
                {
                    PatientCode = $"PAT-{year}-0002",
                    FirstName = "Marcus",
                    LastName = "Vance",
                    DateOfBirth = new DateOnly(1985, 11, 6),
                    Gender = Gender.Male,
                    PhoneNumber = "555-0178",
                    Email = "marcus.vance.sample@example.test",
                    Address = "890 Cedar Crest Rd",
                    City = "Seattle",
                    State = "WA",
                    PostalCode = "98101",
                    BloodGroup = "A+",
                    EmergencyContactName = "Claire Vance",
                    EmergencyContactNumber = "555-0179"
                },
                new()
                {
                    PatientCode = $"PAT-{year}-0003",
                    FirstName = "Priya",
                    LastName = "Nair",
                    DateOfBirth = new DateOnly(1998, 7, 25),
                    Gender = Gender.Female,
                    PhoneNumber = "555-0194",
                    Email = "priya.nair.sample@example.test",
                    Address = "215 Oakridge Blvd",
                    City = "Chicago",
                    State = "IL",
                    PostalCode = "60601",
                    BloodGroup = "B+",
                    EmergencyContactName = "Rohan Nair",
                    EmergencyContactNumber = "555-0195"
                }
            };

            context.Patients.AddRange(samplePatients);
            await context.SaveChangesAsync(cancellationToken);
        }
    }
}
