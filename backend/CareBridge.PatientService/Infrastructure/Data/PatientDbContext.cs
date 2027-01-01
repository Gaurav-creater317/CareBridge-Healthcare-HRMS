using CareBridge.PatientService.Domain.Entities;
using CareBridge.Shared.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CareBridge.PatientService.Infrastructure.Data;

public class PatientDbContext : DbContext
{
    public PatientDbContext(DbContextOptions<PatientDbContext> options) : base(options)
    {
    }

    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<InsuranceDetail> InsuranceDetails => Set<InsuranceDetail>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfiguration(new PatientConfiguration());
        modelBuilder.ApplyConfiguration(new InsuranceDetailConfiguration());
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

public class PatientConfiguration : IEntityTypeConfiguration<Patient>
{
    public void Configure(EntityTypeBuilder<Patient> builder)
    {
        builder.ToTable("Patients", "dbo", t => t.ExcludeFromMigrations());
        builder.HasKey(p => p.Id);

        builder.Property(p => p.PatientCode).IsRequired().HasMaxLength(30);
        builder.HasIndex(p => p.PatientCode).IsUnique();

        builder.Property(p => p.FirstName).IsRequired().HasMaxLength(100);
        builder.Property(p => p.LastName).IsRequired().HasMaxLength(100);
        builder.Property(p => p.DateOfBirth).IsRequired();
        builder.Property(p => p.Gender).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(p => p.PhoneNumber).IsRequired().HasMaxLength(20);
        builder.Property(p => p.Email).IsRequired().HasMaxLength(150);
        builder.HasIndex(p => p.Email);

        builder.Property(p => p.Address).IsRequired().HasMaxLength(250);
        builder.Property(p => p.City).IsRequired().HasMaxLength(100);
        builder.Property(p => p.State).IsRequired().HasMaxLength(100);
        builder.Property(p => p.PostalCode).IsRequired().HasMaxLength(20);
        builder.Property(p => p.BloodGroup).HasMaxLength(10);
        builder.Property(p => p.EmergencyContactName).IsRequired().HasMaxLength(150);
        builder.Property(p => p.EmergencyContactNumber).IsRequired().HasMaxLength(20);

        builder.Property(p => p.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasSentinel((Domain.Enums.PatientStatus)0)
            .HasDefaultValue(Domain.Enums.PatientStatus.Active);

        builder.Property(p => p.UserId).IsRequired(false);
        builder.HasIndex(p => p.UserId).IsUnique().HasFilter("[UserId] IS NOT NULL");
    }
}

public class InsuranceDetailConfiguration : IEntityTypeConfiguration<InsuranceDetail>
{
    public void Configure(EntityTypeBuilder<InsuranceDetail> builder)
    {
        builder.ToTable("InsuranceDetails", "dbo", t => t.ExcludeFromMigrations());
        builder.HasKey(i => i.Id);

        builder.Property(i => i.InsuranceProvider).IsRequired().HasMaxLength(150);
        builder.Property(i => i.PolicyNumber).IsRequired().HasMaxLength(100);
        builder.Property(i => i.PolicyHolderName).IsRequired().HasMaxLength(150);

        builder.HasOne(i => i.Patient)
            .WithMany(p => p.InsuranceDetails)
            .HasForeignKey(i => i.PatientId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(i => new { i.PatientId, i.PolicyNumber }).IsUnique();
    }
}
