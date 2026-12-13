using HealthcareManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HealthcareManagement.Infrastructure.Configurations;

public class PayslipConfiguration : IEntityTypeConfiguration<Payslip>
{
    public void Configure(EntityTypeBuilder<Payslip> builder)
    {
        builder.ToTable("Payslips");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.PaidDays).IsRequired().HasColumnType("decimal(5,2)");
        builder.Property(p => p.LopDays).IsRequired().HasColumnType("decimal(5,2)");
        builder.Property(p => p.OvertimeHours).IsRequired().HasColumnType("decimal(5,2)");

        builder.Property(p => p.BasicAmount).IsRequired().HasColumnType("decimal(18,2)");
        builder.Property(p => p.HraAmount).IsRequired().HasColumnType("decimal(18,2)");
        builder.Property(p => p.SpecialAllowanceAmount).IsRequired().HasColumnType("decimal(18,2)");
        builder.Property(p => p.OvertimeAmount).IsRequired().HasColumnType("decimal(18,2)");
        builder.Property(p => p.NightAllowanceAmount).IsRequired().HasColumnType("decimal(18,2)");
        builder.Property(p => p.CustomEarningsAmount).IsRequired().HasColumnType("decimal(18,2)");
        builder.Property(p => p.GrossEarnings).IsRequired().HasColumnType("decimal(18,2)");

        builder.Property(p => p.PfAmount).IsRequired().HasColumnType("decimal(18,2)");
        builder.Property(p => p.EsiAmount).IsRequired().HasColumnType("decimal(18,2)");
        builder.Property(p => p.ProfessionalTaxAmount).IsRequired().HasColumnType("decimal(18,2)");
        builder.Property(p => p.TdsAmount).IsRequired().HasColumnType("decimal(18,2)");
        builder.Property(p => p.CustomDeductionsAmount).IsRequired().HasColumnType("decimal(18,2)");
        builder.Property(p => p.TotalDeductions).IsRequired().HasColumnType("decimal(18,2)");

        builder.Property(p => p.NetPay).IsRequired().HasColumnType("decimal(18,2)");
        builder.Property(p => p.LopAmount).IsRequired().HasColumnType("decimal(18,2)");
        builder.Property(p => p.AttentionFlag).HasMaxLength(50);

        builder.HasOne(p => p.PayrollRun)
            .WithMany(r => r.Payslips)
            .HasForeignKey(p => p.PayrollRunId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(p => p.Employee)
            .WithMany(e => e.Payslips)
            .HasForeignKey(p => p.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(p => new { p.PayrollRunId, p.EmployeeId }).IsUnique();
    }
}
