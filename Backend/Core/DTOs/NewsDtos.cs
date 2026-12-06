using Backend.Core.Models;

namespace Backend.Core.DTOs;

public class NewsItemPoliticianAttachmentDto
{
    public Guid CandidateProfileId { get; set; }
    public string CandidateName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string Outcome { get; set; } = string.Empty;
    public bool IsRelevantToPromise { get; set; }
    public int AwardedPoints { get; set; }
}

public class AttachPoliticianToLawDto
{
    public Guid CandidateProfileId { get; set; }
    public string Role { get; set; } = LawAttachmentRoles.VotedFor;
    public string Outcome { get; set; } = ActionOutcomes.Positive;
    public bool IsRelevantToPromise { get; set; }
}

public class ReactToNewsItemDto
{
    public string ReactionType { get; set; } = ReactionTypes.Support;
}

public class SummarizeLawRequestDto
{
    public string Title { get; set; } = string.Empty;
    public string DocumentText { get; set; } = string.Empty;
}

public class LawSummaryDto
{
    public string PlainLanguageSummary { get; set; } = string.Empty;
    public List<string> KeyImpacts { get; set; } = [];
    public string Engine { get; set; } = "StructuredFallback";
}

public class NewsItemDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Outcome { get; set; } = string.Empty;
    public string Scope { get; set; } = string.Empty;
    public string? Country { get; set; }
    public string? Region { get; set; }
    public string? City { get; set; }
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
    public int PromiseMultiplier { get; set; }
    public int AwardedPoints { get; set; }
    public int SupportCount { get; set; }
    public int DisputeCount { get; set; }
    public int PeerVerificationPoints { get; set; }
    public int EffectivePoints { get; set; }
    public Guid? CandidateProfileId { get; set; }
    public string? CandidateName { get; set; }
    public Guid? ElectionId { get; set; }
    public string? ElectionTitle { get; set; }
    public List<NewsItemPoliticianAttachmentDto> PoliticianAttachments { get; set; } = [];
    public DateTime PublishedAt { get; set; }
}

public class CreateNewsItemDto
{
    public string Title { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string Type { get; set; } = NewsItemTypes.ElectionAnnouncement;
    public string Outcome { get; set; } = ActionOutcomes.Neutral;
    public string Scope { get; set; } = ElectionScopes.National;
    public string? Country { get; set; }
    public string? Region { get; set; }
    public string? City { get; set; }
    public bool IsRelevantToPromise { get; set; }
    public string? PromiseReference { get; set; }
    public string? SourceUrl { get; set; }
    public string? SourceName { get; set; }
    public string? SourceTier { get; set; }
    public string? SourceOwnership { get; set; }
    public string? ExternalSourceId { get; set; }
    public string? LawDocumentText { get; set; }
    public string? AiSummary { get; set; }
    public Guid? CandidateProfileId { get; set; }
    public Guid? ElectionId { get; set; }
    public List<AttachPoliticianToLawDto> PoliticianAttachments { get; set; } = [];
}

public class NewsFilterDto
{
    public string? Scope { get; set; }
    public string? Country { get; set; }
    public string? Region { get; set; }
    public string? City { get; set; }
    public string? Type { get; set; }
    public Guid? CandidateProfileId { get; set; }
    public Guid? ElectionId { get; set; }
    public bool? PromiseRelevantOnly { get; set; }
}

public class CandidateScoreDto
{
    public Guid CandidateId { get; set; }
    public string CandidateName { get; set; } = string.Empty;
    public int TotalPoints { get; set; }
    public int ActionsCount { get; set; }
    public int PromiseRelevantActionsCount { get; set; }
}

public class PartyScoreDto
{
    public Guid PartyId { get; set; }
    public string PartyName { get; set; } = string.Empty;
    public int MemberCount { get; set; }
    public int TotalPoints { get; set; }
    public double AveragePointsPerMember { get; set; }
}

public class AccountabilityScoreboardDto
{
    public List<CandidateScoreDto> Candidates { get; set; } = [];
    public List<PartyScoreDto> Parties { get; set; } = [];
}
