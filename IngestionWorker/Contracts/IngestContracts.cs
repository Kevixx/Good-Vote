namespace IngestionWorker.Contracts;

public record IngestCivicEvent(
    string SourceName,
    string SourceTier,
    string SourceOwnership,
    string ExternalSourceId,
    string? SourceUrl,
    string Title,
    string Summary,
    string Type,
    string Outcome,
    string Scope,
    string? Country,
    string? Region,
    string? City,
    string? LawDocumentText,
    string? AiSummary,
    DateTime? PublishedAtUtc);

public record IngestCivicBatch(
    string ChannelName,
    List<IngestCivicEvent> Items);

public record IngestionBatchResult(
    string ChannelName,
    int IngestedCount,
    int SkippedDuplicateCount,
    int RejectedCount,
    List<string> Errors);

/// <summary>
/// Pluggable Open/Closed contract for Tier-1 official civic/legislative data channels.
/// </summary>
public interface ICivicChannelConnector
{
    string ChannelName { get; }
    Task<IReadOnlyList<IngestCivicEvent>> FetchLatestAsync(CancellationToken cancellationToken = default);
}
