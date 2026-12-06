using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Backend.Core.Services;
using Backend.Core.DTOs;

namespace Backend.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class PartyController : ControllerBase
{
    private readonly IPartyService _partyService;

    public PartyController(IPartyService partyService)
    {
        _partyService = partyService;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetAllParties()
    {
        var parties = await _partyService.GetAllPartiesAsync();
        return Ok(parties);
    }

    [HttpPost]
    public async Task<IActionResult> CreateParty([FromBody] CreatePartyDto dto)
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized(new { message = "Invalid user token." });
        }

        try
        {
            var party = await _partyService.CreatePartyAsync(userId, dto);
            return CreatedAtAction(nameof(GetParty), new { id = party.Id }, new PartyDto
            {
                Id = party.Id,
                Name = party.Name,
                Description = party.Description,
                FounderCandidateId = party.FounderCandidateId,
                CreatedAt = party.CreatedAt
            });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(403, new { message = ex.Message });
        }
    }

    [HttpGet("{id}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetParty(Guid id)
    {
        var party = await _partyService.GetPartyByIdAsync(id);

        if (party == null) return NotFound(new { message = "Party not found." });

        return Ok(new PartyDto
        {
            Id = party.Id,
            Name = party.Name,
            Description = party.Description,
            FounderCandidateId = party.FounderCandidateId,
            CreatedAt = party.CreatedAt
        });
    }
}
