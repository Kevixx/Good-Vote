using Backend.Core.Models;

namespace Backend.Core.DTOs;

public class IngestCivicEventDto
{
    public string SourceName { get; set; } = string.Empty;
    public string SourceTier { get; set; } = SourceTiers.Tier1Official;
    public string SourceOwnership { get; set; } = string.Empty;
    public string ExternalSourceId { get; set; } = string.Empty;
    public string? SourceUrl { get; set; }

    public string Title { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string Type { get; set; } = NewsItemTypes.LawOrReform;
    public string Outcome { get; set; } = ActionOutcomes.Neutral;
    public string Scope { get; set; } = ElectionScopes.National;
    public string? Country { get; set; }
    public string? Region { get; set; }
    public string? City { get; set; }
    public string? LawDocumentText { get; set; }
    public string? AiSummary { get; set; }
    public DateTime? PublishedAtUtc { get; set; }
}

public class IngestCivicBatchDto
{
    public string ChannelName { get; set; } = string.Empty;
    public List<IngestCivicEventDto> Items { get; set; } = [];
}

public class IngestionBatchResultDto
{
    public string ChannelName { get; set; } = string.Empty;
    public int IngestedCount { get; set; }
    public int SkippedDuplicateCount { get; set; }
    public int RejectedCount { get; set; }
    public List<string> Errors { get; set; } = [];
}
