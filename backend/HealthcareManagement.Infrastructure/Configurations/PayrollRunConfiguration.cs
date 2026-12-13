using HealthcareManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HealthcareManagement.Infrastructure.Configurations;

public class PayrollRunConfiguration : IEntityTypeConfiguration<PayrollRun>
{
    public void Configure(EntityTypeBuilder<PayrollRun> builder)
    {
        builder.ToTable("PayrollRuns");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.PayrollMonth)
            .IsRequired()
            .HasMaxLength(7);

        builder.HasIndex(p => p.PayrollMonth).IsUnique();

        builder.Property(p => p.Status).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(p => p.TotalGrossEarnings).IsRequired().HasColumnType("decimal(18,2)");
        builder.Property(p => p.TotalDeductions).IsRequired().HasColumnType("decimal(18,2)");
        builder.Property(p => p.TotalNetPay).IsRequired().HasColumnType("decimal(18,2)");
        builder.Property(p => p.TotalLopAmount).IsRequired().HasColumnType("decimal(18,2)");

        builder.HasOne(p => p.ProcessedByUser)
            .WithMany()
            .HasForeignKey(p => p.ProcessedByUserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
