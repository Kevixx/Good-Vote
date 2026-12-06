namespace Backend.Core.Models;

public class NewsItem
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string Type { get; set; } = NewsItemTypes.ElectionAnnouncement;
    public string Outcome { get; set; } = ActionOutcomes.Neutral;

    // Location & Scope metadata
    public string Scope { get; set; } = ElectionScopes.National;
    public string? Country { get; set; }
    public string? Region { get; set; }
    public string? City { get; set; }

    // Accountability, Promise Relevance & Law/Reform AI Summary
    public bool IsRelevantToPromise { get; set; }
    public string? PromiseReference { get; set; }
    public string? SourceUrl { get; set; }
    public string? SourceName { get; set; }
    public string? SourceTier { get; set; }
    public string? SourceOwnership { get; set; }
    public string? ExternalSourceId { get; set; }
    public string? LawDocumentText { get; set; }
    public string? AiSummary { get; set; }

    public int BasePoints { get; set; }
    public int PromiseMultiplier { get; set; } = 1;
    public int AwardedPoints { get; set; }

    // Optional links to single Candidate & Election
    public Guid? CandidateProfileId { get; set; }
    public CandidateProfile? CandidateProfile { get; set; }

    public Guid? ElectionId { get; set; }
    public Election? Election { get; set; }

    // Multi-politician attachments for Laws & Reforms + Verified Candidate Peer Reactions
    public List<NewsItemPoliticianAttachment> PoliticianAttachments { get; set; } = [];
    public List<NewsItemReaction> Reactions { get; set; } = [];

    public Guid CreatedByUserId { get; set; }
    public DateTime PublishedAt { get; set; } = DateTime.UtcNow;
}

public class NewsItemPoliticianAttachment
{
    public Guid Id { get; set; }
    public Guid NewsItemId { get; set; }
    public NewsItem NewsItem { get; set; } = null!;

    public Guid CandidateProfileId { get; set; }
    public CandidateProfile CandidateProfile { get; set; } = null!;

    public string Role { get; set; } = LawAttachmentRoles.VotedFor;
    public string Outcome { get; set; } = ActionOutcomes.Positive;
    public bool IsRelevantToPromise { get; set; }
    public int BasePoints { get; set; }
    public int PromiseMultiplier { get; set; } = 1;
    public int AwardedPoints { get; set; }
}

public class NewsItemReaction
{
    public Guid Id { get; set; }
    public Guid NewsItemId { get; set; }
    public NewsItem NewsItem { get; set; } = null!;

    public Guid CandidateProfileId { get; set; }
    public CandidateProfile CandidateProfile { get; set; } = null!;

    public string ReactionType { get; set; } = ReactionTypes.Support;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
