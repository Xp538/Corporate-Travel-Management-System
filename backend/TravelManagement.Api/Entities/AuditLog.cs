namespace TravelManagement.Api.Entities;

public class AuditLog
{
    public long Id { get; set; }
    public string? ActorUserId { get; set; }
    public ApplicationUser? ActorUser { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
}
