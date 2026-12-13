using HealthcareManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HealthcareManagement.Infrastructure.Configurations;

public class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> builder)
    {
        builder.ToTable("Employees");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.EmployeeCode)
            .IsRequired()
            .HasMaxLength(30);

        builder.HasIndex(e => e.EmployeeCode).IsUnique();

        builder.Property(e => e.FirstName).IsRequired().HasMaxLength(100);
        builder.Property(e => e.LastName).IsRequired().HasMaxLength(100);

        builder.Property(e => e.Email).HasMaxLength(150);
        builder.HasIndex(e => e.Email)
            .IsUnique()
            .HasFilter("[Email] IS NOT NULL");

        builder.Property(e => e.Phone).IsRequired().HasMaxLength(20);
        builder.Property(e => e.Designation).IsRequired().HasMaxLength(100);
        builder.Property(e => e.Shift).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(e => e.MonthlyGrossSalary).IsRequired().HasColumnType("decimal(18,2)");
        builder.Property(e => e.DateOfJoining).IsRequired();
        builder.Property(e => e.EmploymentStatus).IsRequired().HasConversion<string>().HasMaxLength(30);

        builder.HasOne(e => e.Department)
            .WithMany(d => d.Employees)
            .HasForeignKey(e => e.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);

        // Optional 1-to-0..1 relationship with User so employees without login accounts are supported
        // without duplicating credentials in the Employees table.
        builder.HasOne(e => e.User)
            .WithOne()
            .HasForeignKey<Employee>(e => e.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(e => e.UserId)
            .IsUnique()
            .HasFilter("[UserId] IS NOT NULL");

        builder.HasIndex(e => new { e.DepartmentId, e.EmploymentStatus });
    }
}
