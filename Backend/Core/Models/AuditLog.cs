using System.ComponentModel.DataAnnotations;

namespace Backend.Core.Models;

/// <summary>
/// Immutable ISO/IEC 27001 audit log entry capturing security-relevant and civic-accountability mutations.
/// Never stores raw secrets, JWTs, passwords, or raw identity documents.
/// </summary>
public class AuditLog
{
    public Guid Id { get; set; }

    /// <summary>ISO 8601 UTC timestamp of when the event occurred.</summary>
    public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;

    /// <summary>Authenticated user ID (JWT sub) when available; null for anonymous/unauthenticated events.</summary>
    public Guid? ActorUserId { get; set; }

    [Required]
    [MaxLength(100)]
    public string Action { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string EntityType { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? EntityId { get; set; }

    [Required]
    [MaxLength(32)]
    public string Outcome { get; set; } = "Success";

    [MaxLength(64)]
    public string? CorrelationId { get; set; }

    [MaxLength(1000)]
    public string? Details { get; set; }
}
