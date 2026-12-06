namespace Backend.Core.Models;

public class CandidateElection
{
    public Guid Id { get; set; }
    public Guid CandidateProfileId { get; set; }
    public CandidateProfile CandidateProfile { get; set; } = null!;

    public Guid ElectionId { get; set; }
    public Election Election { get; set; } = null!;

    public string Position { get; set; } = string.Empty;
    public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;
}
