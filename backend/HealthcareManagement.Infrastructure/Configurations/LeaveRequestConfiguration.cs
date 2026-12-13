using HealthcareManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HealthcareManagement.Infrastructure.Configurations;

public class LeaveRequestConfiguration : IEntityTypeConfiguration<LeaveRequest>
{
    public void Configure(EntityTypeBuilder<LeaveRequest> builder)
    {
        builder.ToTable("LeaveRequests");
        builder.HasKey(l => l.Id);

        builder.Property(l => l.LeaveType).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(l => l.FromDate).IsRequired();
        builder.Property(l => l.ToDate).IsRequired();
        builder.Property(l => l.Reason).IsRequired().HasMaxLength(500);
        builder.Property(l => l.Status).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(l => l.ReviewerNotes).HasMaxLength(500);

        builder.HasOne(l => l.Employee)
            .WithMany(e => e.LeaveRequests)
            .HasForeignKey(l => l.EmployeeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(l => l.ReviewedByUser)
            .WithMany()
            .HasForeignKey(l => l.ReviewedByUserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(l => new { l.Status, l.FromDate });
    }
}
