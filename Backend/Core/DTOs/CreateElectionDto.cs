using Backend.Core.Models;

namespace Backend.Core.DTOs;

public class CreateElectionDto
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Scope { get; set; } = ElectionScopes.National;
    public string? Country { get; set; }
    public string? Region { get; set; }
    public string? City { get; set; }
    public List<string> Positions { get; set; } = [];
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
}
