using HealthcareManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HealthcareManagement.Infrastructure.Configurations;

public class SalaryComponentConfiguration : IEntityTypeConfiguration<SalaryComponent>
{
    public void Configure(EntityTypeBuilder<SalaryComponent> builder)
    {
        builder.ToTable("SalaryComponents");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Name).IsRequired().HasMaxLength(100);
        builder.Property(c => c.ComponentType).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(c => c.CalculationMode).IsRequired().HasConversion<string>().HasMaxLength(30);
        builder.Property(c => c.Value).IsRequired().HasColumnType("decimal(18,2)");

        builder.HasOne(c => c.SalaryConfiguration)
            .WithMany(s => s.Components)
            .HasForeignKey(c => c.SalaryConfigurationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
