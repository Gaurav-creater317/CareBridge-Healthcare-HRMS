namespace HealthcareManagement.Domain.Common;

/// <summary>
/// Base class shared by all database entities to track primary key and audit timestamps.
/// </summary>
public abstract class BaseEntity
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
