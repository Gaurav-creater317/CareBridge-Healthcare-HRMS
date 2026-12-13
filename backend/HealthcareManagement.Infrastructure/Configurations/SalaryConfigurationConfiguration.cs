using HealthcareManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HealthcareManagement.Infrastructure.Configurations;

public class SalaryConfigurationConfiguration : IEntityTypeConfiguration<SalaryConfiguration>
{
    public void Configure(EntityTypeBuilder<SalaryConfiguration> builder)
    {
        builder.ToTable("SalaryConfigurations");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.ConfigName).IsRequired().HasMaxLength(100);

        builder.Property(s => s.BasicPercent).IsRequired().HasColumnType("decimal(5,2)");
        builder.Property(s => s.HraPercent).IsRequired().HasColumnType("decimal(5,2)");
        builder.Property(s => s.OtStartsAfterHours).IsRequired().HasColumnType("decimal(5,2)");
        builder.Property(s => s.OtMultiplier).IsRequired().HasColumnType("decimal(5,2)");
        builder.Property(s => s.NightShiftAllowance).IsRequired().HasColumnType("decimal(18,2)");

        builder.Property(s => s.PfRatePercent).IsRequired().HasColumnType("decimal(5,2)");
        builder.Property(s => s.PfCapAmount).IsRequired().HasColumnType("decimal(18,2)");

        builder.Property(s => s.EsiRatePercent).IsRequired().HasColumnType("decimal(5,2)");
        builder.Property(s => s.EsiGrossLimit).IsRequired().HasColumnType("decimal(18,2)");

        builder.Property(s => s.ProfessionalTaxAmount).IsRequired().HasColumnType("decimal(18,2)");
        builder.Property(s => s.ProfessionalTaxMinEarnings).IsRequired().HasColumnType("decimal(18,2)");

        builder.Property(s => s.TdsStandardDeduction).IsRequired().HasColumnType("decimal(18,2)");
        builder.Property(s => s.TdsCessPercent).IsRequired().HasColumnType("decimal(5,2)");
    }
}
