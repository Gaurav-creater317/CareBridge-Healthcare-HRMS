using CareBridge.Shared.Models;

namespace CareBridge.IdentityService.Domain.Entities;

public class AuditLog : BaseEntity
{
    public int? ActorUserId { get; set; }
    public User? ActorUser { get; set; }
    public string? ActorUsername { get; set; }
    public string? ActorRole { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string? EntityId { get; set; }
    public string? Details { get; set; }
    public string? IpAddress { get; set; }
}
