using CareBridge.AppointmentService.Domain.Entities;
using CareBridge.Shared.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CareBridge.AppointmentService.Infrastructure.Data;

public class AppointmentDbContext : DbContext
{
    public AppointmentDbContext(DbContextOptions<AppointmentDbContext> options) : base(options)
    {
    }

    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<DoctorSchedule> DoctorSchedules => Set<DoctorSchedule>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("appt");
        modelBuilder.ApplyConfiguration(new AppointmentConfiguration());
        modelBuilder.ApplyConfiguration(new DoctorScheduleConfiguration());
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

public class AppointmentConfiguration : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> builder)
    {
        builder.ToTable("Appointments", "appt");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.AppointmentCode).IsRequired().HasMaxLength(30);
        builder.HasIndex(a => a.AppointmentCode).IsUnique();

        builder.Property(a => a.PatientCode).IsRequired().HasMaxLength(30);
        builder.Property(a => a.PatientName).IsRequired().HasMaxLength(200);
        builder.Property(a => a.DoctorName).IsRequired().HasMaxLength(150);
        builder.Property(a => a.VisitType).IsRequired().HasMaxLength(50);
        builder.Property(a => a.Status).IsRequired().HasConversion<string>().HasMaxLength(25);
        builder.Property(a => a.Reason).IsRequired().HasMaxLength(500);
        builder.Property(a => a.Notes).HasMaxLength(1000);
        builder.Property(a => a.CancelledReason).HasMaxLength(300);

        builder.HasIndex(a => new { a.DoctorUserId, a.AppointmentDate });
        builder.HasIndex(a => new { a.PatientId, a.AppointmentDate });
    }
}

public class DoctorScheduleConfiguration : IEntityTypeConfiguration<DoctorSchedule>
{
    public void Configure(EntityTypeBuilder<DoctorSchedule> builder)
    {
        builder.ToTable("DoctorSchedules", "appt");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.DoctorName).IsRequired().HasMaxLength(150);
        builder.HasIndex(s => new { s.DoctorUserId, s.DayOfWeek }).IsUnique();
    }
}
