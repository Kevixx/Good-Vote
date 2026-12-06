using Backend.Core.DTOs;
using Backend.Core.Interfaces;
using Backend.Core.Models;

namespace Backend.Core.Services;

/// <summary>
/// Processes verified batches pushed from the standalone IngestionWorker 3rd service.
/// Enforces Tiered Source Trust (rejects Tier-3/unknown sources, forces Tier-2 media to 0 pts),
/// canonical deduplication by (SourceName, ExternalSourceId), neutral AI law summaries,
/// and immutable ISO/IEC 27001 audit logging.
/// </summary>
public class IngestionService : IIngestionService
{
    private const int MaxBatchSize = 100;
    private readonly INewsRepository _newsRepository;
    private readonly ILawSummaryService? _lawSummaryService;
    private readonly IAuditService? _auditService;

    public IngestionService(
        INewsRepository newsRepository,
        ILawSummaryService? lawSummaryService = null,
        IAuditService? auditService = null)
    {
        _newsRepository = newsRepository;
        _lawSummaryService = lawSummaryService;
        _auditService = auditService;
    }

    public async Task<IngestionBatchResultDto> IngestBatchAsync(IngestCivicBatchDto batch)
    {
        if (batch == null || batch.Items == null || batch.Items.Count == 0)
            throw new ArgumentException("Ingestion batch must include at least one item.");

        if (batch.Items.Count > MaxBatchSize)
            throw new ArgumentException($"Ingestion batch cannot exceed {MaxBatchSize} items per request.");

        var channel = string.IsNullOrWhiteSpace(batch.ChannelName) ? "UnknownChannel" : batch.ChannelName.Trim();
        var result = new IngestionBatchResultDto { ChannelName = channel };

        foreach (var item in batch.Items)
        {
            var validationError = ValidateEvent(item);
            if (validationError != null)
            {
                result.RejectedCount++;
                result.Errors.Add(validationError);
                continue;
            }

            var sourceName = item.SourceName.Trim();
            var externalId = item.ExternalSourceId.Trim();
            var normalizedTier = SourceTiers.Normalize(item.SourceTier)!;
            var normalizedType = NewsItemTypes.Normalize(item.Type) ?? NewsItemTypes.LawOrReform;
            var normalizedScope = ElectionScopes.Normalize(item.Scope) ?? ElectionScopes.National;

            // Canonical Event Deduplication: never duplicate or multiply points across nightly syncs
            var existing = await _newsRepository.GetByExternalSourceAsync(sourceName, externalId);
            if (existing != null)
            {
                result.SkippedDuplicateCount++;
                continue;
            }

            // Anti-astroturf rule: Tier-2 media is strictly informational context (Neutral / 0 pts).
            // Tier-1 laws/announcements start Neutral until promise-consistency review links them.
            var outcome = normalizedTier == SourceTiers.Tier2AccreditedMedia
                ? ActionOutcomes.Neutral
                : ActionOutcomes.Normalize(item.Outcome) ?? ActionOutcomes.Neutral;

            var aiSummary = string.IsNullOrWhiteSpace(item.AiSummary) ? null : item.AiSummary.Trim();
            var lawDoc = string.IsNullOrWhiteSpace(item.LawDocumentText) ? null : item.LawDocumentText.Trim();

            if (normalizedType == NewsItemTypes.LawOrReform
                && string.IsNullOrWhiteSpace(aiSummary)
                && !string.IsNullOrWhiteSpace(lawDoc)
                && lawDoc.Length >= 20
                && _lawSummaryService != null)
            {
                var summaryResult = await _lawSummaryService.SummarizeAsync(new SummarizeLawRequestDto
                {
                    Title = item.Title.Trim(),
                    DocumentText = lawDoc
                });
                aiSummary = summaryResult.PlainLanguageSummary;
            }

            var entity = new NewsItem
            {
                Id = Guid.NewGuid(),
                Title = item.Title.Trim(),
                Summary = item.Summary.Trim(),
                Type = normalizedType,
                Outcome = outcome,
                Scope = normalizedScope,
                Country = string.IsNullOrWhiteSpace(item.Country) ? null : item.Country.Trim(),
                Region = string.IsNullOrWhiteSpace(item.Region) ? null : item.Region.Trim(),
                City = string.IsNullOrWhiteSpace(item.City) ? null : item.City.Trim(),
                IsRelevantToPromise = false,
                SourceUrl = string.IsNullOrWhiteSpace(item.SourceUrl) ? null : item.SourceUrl.Trim(),
                SourceName = sourceName,
                SourceTier = normalizedTier,
                SourceOwnership = string.IsNullOrWhiteSpace(item.SourceOwnership) ? null : item.SourceOwnership.Trim(),
                ExternalSourceId = externalId,
                LawDocumentText = lawDoc,
                AiSummary = aiSummary,
                BasePoints = 0,
                PromiseMultiplier = 1,
                AwardedPoints = 0,
                CreatedByUserId = Guid.Empty,
                PublishedAt = item.PublishedAtUtc?.ToUniversalTime() ?? DateTime.UtcNow
            };

            await _newsRepository.AddAsync(entity);
            result.IngestedCount++;
        }

        if (_auditService != null)
        {
            await _auditService.RecordAsync(
                action: "Ingestion.BatchSynced",
                entityType: nameof(NewsItem),
                entityId: channel,
                actorUserId: null,
                outcome: "Success",
                details: $"Channel '{channel}': ingested={result.IngestedCount}, duplicates={result.SkippedDuplicateCount}, rejected={result.RejectedCount}");
        }

        return result;
    }

    private static string? ValidateEvent(IngestCivicEventDto? item)
    {
        if (item == null) return "Null event entry.";
        if (string.IsNullOrWhiteSpace(item.SourceName)) return "SourceName is required.";
        if (string.IsNullOrWhiteSpace(item.ExternalSourceId)) return "ExternalSourceId is required for canonical deduplication.";
        if (SourceTiers.Normalize(item.SourceTier) == null)
            return $"Rejected untrusted SourceTier '{item.SourceTier}'. Allowed: {string.Join(", ", SourceTiers.Allowed)}.";
        if (string.IsNullOrWhiteSpace(item.Title) || item.Title.Trim().Length < 5)
            return $"Event '{item.ExternalSourceId}' title must be at least 5 characters.";
        if (string.IsNullOrWhiteSpace(item.Summary) || item.Summary.Trim().Length < 15)
            return $"Event '{item.ExternalSourceId}' summary must be at least 15 characters.";
        return null;
    }
}
