namespace Backend.Core.DTOs;

public class PartyDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public Guid FounderCandidateId { get; set; }
    public DateTime CreatedAt { get; set; }
}
