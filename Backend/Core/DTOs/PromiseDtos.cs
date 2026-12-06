namespace Backend.Core.DTOs;

public class PromiseStatusUpdateDto
{
    public Guid Id { get; set; }
    public string PreviousStatus { get; set; } = string.Empty;
    public string NewStatus { get; set; } = string.Empty;
    public string Rationale { get; set; } = string.Empty;
    public string? EvidenceUrl { get; set; }
    public DateTime ChangedAt { get; set; }
}

public class CandidatePromiseDto
{
    public Guid Id { get; set; }
    public Guid CandidateProfileId { get; set; }
    public Guid? ElectionId { get; set; }
    public string? ElectionTitle { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
    public string Topic { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime? TargetDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public List<PromiseStatusUpdateDto> StatusHistory { get; set; } = [];
}

public class CreatePromiseDto
{
    public string Title { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
    public string Topic { get; set; } = string.Empty;
    public Guid? ElectionId { get; set; }
    public DateTime? TargetDate { get; set; }
}

public class UpdatePromiseStatusDto
{
    public string NewStatus { get; set; } = string.Empty;
    public string Rationale { get; set; } = string.Empty;
    public string? EvidenceUrl { get; set; }
}

public class CandidateScorecardDto
{
    public Guid CandidateId { get; set; }
    public int TotalPoints { get; set; }
    public int TotalPromises { get; set; }
    public int FulfilledCount { get; set; }
    public int InProgressCount { get; set; }
    public int ProposedCount { get; set; }
    public int CompromisedCount { get; set; }
    public int BrokenCount { get; set; }
    public double FulfillmentRatePercent { get; set; }
    public List<CandidatePromiseDto> Promises { get; set; } = [];
    public List<NewsItemDto> RecentActions { get; set; } = [];
}
