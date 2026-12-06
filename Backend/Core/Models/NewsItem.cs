namespace Backend.Core.Models;

public class NewsItem
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string Type { get; set; } = NewsItemTypes.ElectionAnnouncement;
    public string Outcome { get; set; } = ActionOutcomes.Neutral;

    // Location & Scope metadata (matches ElectionScopes for seamless filtering)
    public string Scope { get; set; } = ElectionScopes.National;
    public string? Country { get; set; }
    public string? Region { get; set; }
    public string? City { get; set; }

    // Accountability & Promise Relevance
    public bool IsRelevantToPromise { get; set; }
    public string? PromiseReference { get; set; }
    public string? SourceUrl { get; set; }

    public int BasePoints { get; set; }
    public int PromiseMultiplier { get; set; } = 1;
    public int AwardedPoints { get; set; }

    // Optional links to Candidate & Election
    public Guid? CandidateProfileId { get; set; }
    public CandidateProfile? CandidateProfile { get; set; }

    public Guid? ElectionId { get; set; }
    public Election? Election { get; set; }

    public Guid CreatedByUserId { get; set; }
    public DateTime PublishedAt { get; set; } = DateTime.UtcNow;
}
