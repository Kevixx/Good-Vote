using Backend.Core.DTOs;

namespace Backend.Core.Services;

public interface IAuditService
{
    Task RecordAsync(
        string action,
        string entityType,
        string? entityId = null,
        Guid? actorUserId = null,
        string outcome = "Success",
        string? details = null,
        string? correlationId = null);

    Task<List<AuditLogDto>> GetMyAuditTrailAsync(Guid actorUserId, int limit = 50);
}
