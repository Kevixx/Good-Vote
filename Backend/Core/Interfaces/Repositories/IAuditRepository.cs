using Backend.Core.Models;

namespace Backend.Core.Interfaces;

public interface IAuditRepository
{
    Task AddAsync(AuditLog entry);
    Task<List<AuditLog>> GetRecentAsync(int limit = 50, Guid? actorUserId = null, string? entityType = null);
}
