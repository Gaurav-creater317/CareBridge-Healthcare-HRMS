using HealthcareManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HealthcareManagement.Infrastructure.Configurations;

public class PreAuthorizationDocumentConfiguration : IEntityTypeConfiguration<PreAuthorizationDocument>
{
    public void Configure(EntityTypeBuilder<PreAuthorizationDocument> builder)
    {
        builder.ToTable("PreAuthorizationDocuments");
        builder.HasKey(d => d.Id);

        builder.Property(d => d.OriginalFileName).IsRequired().HasMaxLength(255);
        builder.Property(d => d.StoredFileName).IsRequired().HasMaxLength(255);
        builder.Property(d => d.ContentType).IsRequired().HasMaxLength(100);
        builder.Property(d => d.FileSizeBytes).IsRequired();

        builder.HasOne(d => d.PreAuthorization)
            .WithMany(pa => pa.Documents)
            .HasForeignKey(d => d.PreAuthorizationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
