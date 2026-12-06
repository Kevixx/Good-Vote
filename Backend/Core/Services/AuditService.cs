using System.Text.RegularExpressions;
using Backend.Core.DTOs;
using Backend.Core.Interfaces;
using Backend.Core.Models;
using Microsoft.Extensions.Logging;

namespace Backend.Core.Services;

/// <summary>
/// ISO/IEC 27001-aligned audit logging service: enforces UTC ISO 8601 timestamps,
/// redacts accidental secrets/tokens/control characters, emits structured logs,
/// and persists immutable audit records.
/// </summary>
public partial class AuditService : IAuditService
{
    private const int MaxDetailsLength = 1000;
    private readonly IAuditRepository _repository;
    private readonly ILogger<AuditService> _logger;

    public AuditService(IAuditRepository repository, ILogger<AuditService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task RecordAsync(
        string action,
        string entityType,
        string? entityId = null,
        Guid? actorUserId = null,
        string outcome = "Success",
        string? details = null,
        string? correlationId = null)
    {
        var entry = new AuditLog
        {
            Id = Guid.NewGuid(),
            TimestampUtc = DateTime.UtcNow,
            ActorUserId = actorUserId,
            Action = SanitizeToken(action, 100, "Unknown"),
            EntityType = SanitizeToken(entityType, 100, "Unknown"),
            EntityId = string.IsNullOrWhiteSpace(entityId) ? null : SanitizeToken(entityId, 100, ""),
            Outcome = SanitizeToken(outcome, 32, "Success"),
            CorrelationId = SanitizeCorrelationId(correlationId),
            Details = SanitizeDetails(details)
        };

        _logger.LogInformation(
            "ISO27001_AUDIT Action={Action} EntityType={EntityType} EntityId={EntityId} ActorUserId={ActorUserId} Outcome={Outcome} CorrelationId={CorrelationId} TimestampUtc={TimestampUtc}",
            entry.Action,
            entry.EntityType,
            entry.EntityId ?? "-",
            entry.ActorUserId?.ToString() ?? "anonymous",
            entry.Outcome,
            entry.CorrelationId ?? "-",
            entry.TimestampUtc.ToString("O"));

        await _repository.AddAsync(entry);
    }

    public async Task<List<AuditLogDto>> GetMyAuditTrailAsync(Guid actorUserId, int limit = 50)
    {
        var clamped = Math.Clamp(limit, 1, 200);
        var entries = await _repository.GetRecentAsync(clamped, actorUserId: actorUserId);

        return entries.Select(e => new AuditLogDto
        {
            Id = e.Id,
            TimestampUtc = e.TimestampUtc,
            ActorUserId = e.ActorUserId,
            Action = e.Action,
            EntityType = e.EntityType,
            EntityId = e.EntityId,
            Outcome = e.Outcome,
            CorrelationId = e.CorrelationId,
            Details = e.Details
        }).ToList();
    }

    /// <summary>
    /// Removes newlines/control characters (preventing log forging) and redacts accidental
    /// Bearer tokens, JWTs, passwords, or connection-string secrets before persistence.
    /// </summary>
    public static string? SanitizeDetails(string? details)
    {
        if (string.IsNullOrWhiteSpace(details)) return null;

        var singleLine = ControlCharsRegex().Replace(details, " ").Trim();
        singleLine = BearerTokenRegex().Replace(singleLine, "Bearer [REDACTED]");
        singleLine = JwtRegex().Replace(singleLine, "[REDACTED_JWT]");
        singleLine = SecretKeyValueRegex().Replace(singleLine, "$1=[REDACTED]");

        return singleLine.Length > MaxDetailsLength
            ? singleLine[..MaxDetailsLength]
            : singleLine;
    }

    public static string? SanitizeCorrelationId(string? correlationId)
    {
        if (string.IsNullOrWhiteSpace(correlationId)) return null;
        var cleaned = SafeCorrelationRegex().Replace(correlationId.Trim(), "");
        if (string.IsNullOrEmpty(cleaned)) return null;
        return cleaned.Length > 64 ? cleaned[..64] : cleaned;
    }

    private static string SanitizeToken(string? value, int maxLength, string fallback)
    {
        if (string.IsNullOrWhiteSpace(value)) return fallback;
        var cleaned = ControlCharsRegex().Replace(value, "").Trim();
        if (string.IsNullOrEmpty(cleaned)) return fallback;
        return cleaned.Length > maxLength ? cleaned[..maxLength] : cleaned;
    }

    [GeneratedRegex(@"[\r\n\t\x00-\x1F\x7F]+")]
    private static partial Regex ControlCharsRegex();

    [GeneratedRegex(@"Bearer\s+[A-Za-z0-9\-_\.=]+", RegexOptions.IgnoreCase)]
    private static partial Regex BearerTokenRegex();

    [GeneratedRegex(@"\beyJ[A-Za-z0-9\-_]+\.[A-Za-z0-9\-_]+\.[A-Za-z0-9\-_]+\b")]
    private static partial Regex JwtRegex();

    [GeneratedRegex(@"(password|pwd|secret|apikey|api_key|token)\s*=\s*[^\s;,&]+", RegexOptions.IgnoreCase)]
    private static partial Regex SecretKeyValueRegex();

    [GeneratedRegex(@"[^A-Za-z0-9\-_.]")]
    private static partial Regex SafeCorrelationRegex();
}
