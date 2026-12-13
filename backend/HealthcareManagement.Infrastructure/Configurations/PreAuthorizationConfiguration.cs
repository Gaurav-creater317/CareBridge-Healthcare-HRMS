using HealthcareManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HealthcareManagement.Infrastructure.Configurations;

public class PreAuthorizationConfiguration : IEntityTypeConfiguration<PreAuthorization>
{
    public void Configure(EntityTypeBuilder<PreAuthorization> builder)
    {
        builder.ToTable("PreAuthorizations");
        builder.HasKey(pa => pa.Id);

        builder.Property(pa => pa.RequestNumber)
            .IsRequired()
            .HasMaxLength(30);

        builder.HasIndex(pa => pa.RequestNumber).IsUnique();

        builder.Property(pa => pa.RequestedProcedure).IsRequired().HasMaxLength(250);
        builder.Property(pa => pa.ReasonForRequest).IsRequired().HasMaxLength(1000);
        builder.Property(pa => pa.EstimatedCost).IsRequired().HasColumnType("decimal(18,2)");
        builder.Property(pa => pa.RequestDate).IsRequired();
        builder.Property(pa => pa.Status).IsRequired().HasConversion<string>().HasMaxLength(30);
        builder.Property(pa => pa.AdditionalNotes).HasMaxLength(1000);

        builder.HasOne(pa => pa.Patient)
            .WithMany(p => p.PreAuthorizations)
            .HasForeignKey(pa => pa.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(pa => pa.InsuranceDetail)
            .WithMany(i => i.PreAuthorizations)
            .HasForeignKey(pa => pa.InsuranceDetailId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
