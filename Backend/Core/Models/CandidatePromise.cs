namespace Backend.Core.Models;

public static class PromiseStatuses
{
    public const string Proposed = "Proposed";
    public const string InProgress = "InProgress";
    public const string Fulfilled = "Fulfilled";
    public const string Compromised = "Compromised";
    public const string Broken = "Broken";

    public static readonly IReadOnlyList<string> Allowed =
    [
        Proposed,
        InProgress,
        Fulfilled,
        Compromised,
        Broken
    ];

    public static string? Normalize(string? status)
    {
        if (string.IsNullOrWhiteSpace(status)) return null;
        return Allowed.FirstOrDefault(s => s.Equals(status.Trim(), StringComparison.OrdinalIgnoreCase));
    }
}

public class CandidatePromise
{
    public Guid Id { get; set; }
    public Guid CandidateProfileId { get; set; }
    public CandidateProfile CandidateProfile { get; set; } = null!;

    public Guid? ElectionId { get; set; }
    public Election? Election { get; set; }

    public string Title { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
    public string Topic { get; set; } = string.Empty;
    public string Status { get; set; } = PromiseStatuses.Proposed;
    public DateTime? TargetDate { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public List<PromiseStatusUpdate> StatusHistory { get; set; } = [];
}

public class PromiseStatusUpdate
{
    public Guid Id { get; set; }
    public Guid CandidatePromiseId { get; set; }
    public CandidatePromise CandidatePromise { get; set; } = null!;

    public string PreviousStatus { get; set; } = string.Empty;
    public string NewStatus { get; set; } = string.Empty;
    public string Rationale { get; set; } = string.Empty;
    public string? EvidenceUrl { get; set; }
    public Guid UpdatedByUserId { get; set; }
    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
}
