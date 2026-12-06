namespace Backend.Core.DTOs;

public class AuditLogDto
{
    public Guid Id { get; set; }
    public DateTime TimestampUtc { get; set; }
    public Guid? ActorUserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string? EntityId { get; set; }
    public string Outcome { get; set; } = string.Empty;
    public string? CorrelationId { get; set; }
    public string? Details { get; set; }
}
