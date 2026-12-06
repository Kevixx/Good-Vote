namespace Backend.Core.DTOs;

public class CandidateFilterDto
{
    public string? Query { get; set; }
    public List<string>? Beliefs { get; set; }
    public Guid? ElectionId { get; set; }
    public string? Scope { get; set; }
    public string? Position { get; set; }
    public Guid? PartyId { get; set; }
}
