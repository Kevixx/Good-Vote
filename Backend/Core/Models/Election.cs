namespace Backend.Core.Models;

public class Election
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Scope { get; set; } = ElectionScopes.National;
    public string? Country { get; set; }
    public string? Region { get; set; }
    public string? City { get; set; }
    public List<string> Positions { get; set; } = [];
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }

    // Track who created the event (Admin/Moderator tracking)
    public Guid CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<CandidateElection> CandidateRegistrations { get; set; } = new List<CandidateElection>();
}
