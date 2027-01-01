using CareBridge.ClinicalService.Domain.Entities;
using CareBridge.Shared.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CareBridge.ClinicalService.Infrastructure.Data;

public class ClinicalDbContext : DbContext
{
    public ClinicalDbContext(DbContextOptions<ClinicalDbContext> options) : base(options)
    {
    }

    public DbSet<Encounter> Encounters => Set<Encounter>();
    public DbSet<Vital> Vitals => Set<Vital>();
    public DbSet<SoapNote> SoapNotes => Set<SoapNote>();
    public DbSet<SoapNoteAmendment> SoapNoteAmendments => Set<SoapNoteAmendment>();
    public DbSet<Prescription> Prescriptions => Set<Prescription>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("clinical");
        modelBuilder.ApplyConfiguration(new EncounterConfiguration());
        modelBuilder.ApplyConfiguration(new VitalConfiguration());
        modelBuilder.ApplyConfiguration(new SoapNoteConfiguration());
        modelBuilder.ApplyConfiguration(new SoapNoteAmendmentConfiguration());
        modelBuilder.ApplyConfiguration(new PrescriptionConfiguration());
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

public class EncounterConfiguration : IEntityTypeConfiguration<Encounter>
{
    public void Configure(EntityTypeBuilder<Encounter> builder)
    {
        builder.ToTable("Encounters", "clinical");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.EncounterCode).IsRequired().HasMaxLength(30);
        builder.HasIndex(e => e.EncounterCode).IsUnique();
        builder.Property(e => e.PatientCode).IsRequired().HasMaxLength(30);
        builder.Property(e => e.PatientName).IsRequired().HasMaxLength(200);
        builder.Property(e => e.ProviderName).IsRequired().HasMaxLength(150);
        builder.Property(e => e.VisitType).IsRequired().HasMaxLength(50);
        builder.Property(e => e.Status).IsRequired().HasConversion<string>().HasMaxLength(25);
        builder.Property(e => e.ChiefComplaint).HasMaxLength(500);
        builder.HasIndex(e => new { e.PatientId, e.EncounterDate });
        builder.HasIndex(e => new { e.ProviderUserId, e.EncounterDate });
    }
}

public class VitalConfiguration : IEntityTypeConfiguration<Vital>
{
    public void Configure(EntityTypeBuilder<Vital> builder)
    {
        builder.ToTable("Vitals", "clinical");
        builder.HasKey(v => v.Id);
        builder.Property(v => v.BloodPressure).IsRequired().HasMaxLength(20);
        builder.Property(v => v.TemperatureF).HasColumnType("decimal(5,2)");
        builder.Property(v => v.HeightCm).HasColumnType("decimal(6,2)");
        builder.Property(v => v.WeightKg).HasColumnType("decimal(6,2)");
        builder.Property(v => v.RecordedByName).IsRequired().HasMaxLength(150);
        builder.HasOne(v => v.Encounter).WithMany(e => e.Vitals).HasForeignKey(v => v.EncounterId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class SoapNoteConfiguration : IEntityTypeConfiguration<SoapNote>
{
    public void Configure(EntityTypeBuilder<SoapNote> builder)
    {
        builder.ToTable("SoapNotes", "clinical");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Subjective).HasMaxLength(4000);
        builder.Property(s => s.Objective).HasMaxLength(4000);
        builder.Property(s => s.Assessment).HasMaxLength(4000);
        builder.Property(s => s.Plan).HasMaxLength(4000);
        builder.Property(s => s.AllergiesReviewed).IsRequired().HasMaxLength(60);
        builder.Property(s => s.MedicationReconciliation).IsRequired().HasMaxLength(60);
        builder.Property(s => s.FollowUpTimeframe).HasMaxLength(100);
        builder.Property(s => s.VisitDisposition).HasMaxLength(100);
        builder.Property(s => s.Status).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(s => s.SignedByName).HasMaxLength(150);
        builder.HasIndex(s => s.EncounterId).IsUnique();
        builder.HasOne(s => s.Encounter).WithOne(e => e.SoapNote).HasForeignKey<SoapNote>(s => s.EncounterId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class SoapNoteAmendmentConfiguration : IEntityTypeConfiguration<SoapNoteAmendment>
{
    public void Configure(EntityTypeBuilder<SoapNoteAmendment> builder)
    {
        builder.ToTable("SoapNoteAmendments", "clinical");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Reason).IsRequired().HasMaxLength(250);
        builder.Property(a => a.AmendmentText).IsRequired().HasMaxLength(2000);
        builder.Property(a => a.AmendedByName).IsRequired().HasMaxLength(150);
        builder.HasOne(a => a.SoapNote).WithMany(s => s.Amendments).HasForeignKey(a => a.SoapNoteId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class PrescriptionConfiguration : IEntityTypeConfiguration<Prescription>
{
    public void Configure(EntityTypeBuilder<Prescription> builder)
    {
        builder.ToTable("Prescriptions", "clinical");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.PrescriptionCode).IsRequired().HasMaxLength(30);
        builder.HasIndex(p => p.PrescriptionCode).IsUnique();
        builder.Property(p => p.PatientCode).IsRequired().HasMaxLength(30);
        builder.Property(p => p.PatientName).IsRequired().HasMaxLength(200);
        builder.Property(p => p.MedicationName).IsRequired().HasMaxLength(150);
        builder.Property(p => p.Dosage).IsRequired().HasMaxLength(80);
        builder.Property(p => p.Directions).IsRequired().HasMaxLength(250);
        builder.Property(p => p.Frequency).IsRequired().HasMaxLength(100);
        builder.Property(p => p.Duration).IsRequired().HasMaxLength(100);
        builder.Property(p => p.PharmacyName).IsRequired().HasMaxLength(150);
        builder.Property(p => p.Status).IsRequired().HasConversion<string>().HasMaxLength(25);
        builder.Property(p => p.PrescribedByName).IsRequired().HasMaxLength(150);
        builder.HasOne(p => p.Encounter).WithMany(e => e.Prescriptions).HasForeignKey(p => p.EncounterId).OnDelete(DeleteBehavior.SetNull);
    }
}
