using CareBridge.BillingService.Domain.Entities;
using CareBridge.Shared.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CareBridge.BillingService.Infrastructure.Data;

public class BillingDbContext : DbContext
{
    public BillingDbContext(DbContextOptions<BillingDbContext> options) : base(options)
    {
    }

    public DbSet<PreAuthorization> PreAuthorizations => Set<PreAuthorization>();
    public DbSet<PreAuthorizationDocument> PreAuthorizationDocuments => Set<PreAuthorizationDocument>();
    public DbSet<Claim> Claims => Set<Claim>();
    public DbSet<Payment> Payments => Set<Payment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("billing");
        modelBuilder.ApplyConfiguration(new PreAuthorizationConfiguration());
        modelBuilder.ApplyConfiguration(new PreAuthorizationDocumentConfiguration());
        modelBuilder.ApplyConfiguration(new ClaimConfiguration());
        modelBuilder.ApplyConfiguration(new PaymentConfiguration());
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = now;
                entry.Entity.UpdatedAt = now;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = now;
            }
        }
        return base.SaveChangesAsync(cancellationToken);
    }
}

public class PreAuthorizationConfiguration : IEntityTypeConfiguration<PreAuthorization>
{
    public void Configure(EntityTypeBuilder<PreAuthorization> builder)
    {
        builder.ToTable("PreAuthorizations", "dbo", t => t.ExcludeFromMigrations());
        builder.HasKey(pa => pa.Id);
        builder.Property(pa => pa.RequestNumber).IsRequired().HasMaxLength(30);
        builder.Property(pa => pa.RequestedProcedure).IsRequired().HasMaxLength(200);
        builder.Property(pa => pa.ReasonForRequest).IsRequired().HasMaxLength(1000);
        builder.Property(pa => pa.EstimatedCost).HasColumnType("decimal(18,2)");
        builder.Property(pa => pa.Status).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(pa => pa.AdditionalNotes).HasMaxLength(1000);
    }
}

public class PreAuthorizationDocumentConfiguration : IEntityTypeConfiguration<PreAuthorizationDocument>
{
    public void Configure(EntityTypeBuilder<PreAuthorizationDocument> builder)
    {
        builder.ToTable("PreAuthorizationDocuments", "dbo", t => t.ExcludeFromMigrations());
        builder.HasKey(d => d.Id);
        builder.Property(d => d.OriginalFileName).IsRequired().HasMaxLength(260);
        builder.Property(d => d.StoredFileName).IsRequired().HasMaxLength(260);
        builder.Property(d => d.ContentType).IsRequired().HasMaxLength(120);
        builder.HasOne(d => d.PreAuthorization).WithMany(pa => pa.Documents).HasForeignKey(d => d.PreAuthorizationId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class ClaimConfiguration : IEntityTypeConfiguration<Claim>
{
    public void Configure(EntityTypeBuilder<Claim> builder)
    {
        builder.ToTable("Claims", "billing");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.ClaimNumber).IsRequired().HasMaxLength(30);
        builder.HasIndex(c => c.ClaimNumber).IsUnique();
        builder.Property(c => c.PatientCode).IsRequired().HasMaxLength(30);
        builder.Property(c => c.PatientName).IsRequired().HasMaxLength(200);
        builder.Property(c => c.PayerName).IsRequired().HasMaxLength(150);
        builder.Property(c => c.BilledAmount).HasColumnType("decimal(18,2)");
        builder.Property(c => c.PaidAmount).HasColumnType("decimal(18,2)");
        builder.Property(c => c.Status).IsRequired().HasConversion<string>().HasMaxLength(25);
        builder.Property(c => c.DenialReason).HasMaxLength(400);
        builder.HasIndex(c => new { c.PatientId, c.ServiceDate });
    }
}

public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("Payments", "billing");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Amount).HasColumnType("decimal(18,2)");
        builder.Property(p => p.Method).IsRequired().HasConversion<string>().HasMaxLength(30);
        builder.Property(p => p.ReferenceNumber).IsRequired().HasMaxLength(100);
        builder.HasOne(p => p.Claim).WithMany(c => c.Payments).HasForeignKey(p => p.ClaimId).OnDelete(DeleteBehavior.Cascade);
    }
}
