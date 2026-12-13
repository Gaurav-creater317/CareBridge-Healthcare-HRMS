using HealthcareManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HealthcareManagement.Infrastructure.Configurations;

public class InsuranceDetailConfiguration : IEntityTypeConfiguration<InsuranceDetail>
{
    public void Configure(EntityTypeBuilder<InsuranceDetail> builder)
    {
        builder.ToTable("InsuranceDetails");
        builder.HasKey(i => i.Id);

        builder.Property(i => i.InsuranceProvider).IsRequired().HasMaxLength(150);
        builder.Property(i => i.PolicyNumber).IsRequired().HasMaxLength(100);
        builder.Property(i => i.PolicyHolderName).IsRequired().HasMaxLength(150);

        builder.HasIndex(i => new { i.PatientId, i.PolicyNumber }).IsUnique();

        builder.HasOne(i => i.Patient)
            .WithMany(p => p.InsuranceDetails)
            .HasForeignKey(i => i.PatientId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
