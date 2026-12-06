namespace Backend.Core.DTOs;

public class CandidateElectionDto
{
    public Guid ElectionId { get; set; }
    public string ElectionTitle { get; set; } = string.Empty;
    public string ElectionScope { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
}

public class RegisterCandidateElectionDto
{
    public Guid ElectionId { get; set; }
    public string Position { get; set; } = string.Empty;
}
