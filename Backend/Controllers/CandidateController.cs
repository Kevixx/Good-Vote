using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Backend.Core.DTOs;
using Backend.Core.Interfaces;
using Backend.Core.Services;

namespace Backend.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class CandidateController : ControllerBase
{
    private readonly ICandidateService _candidateService;

    public CandidateController(ICandidateService candidateService)
    {
        _candidateService = candidateService;
    }

    [HttpPost]
    public async Task<IActionResult> CreateProfile([FromBody] CreateCandidateDto dto)
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized(new { message = "Invalid user token." });

        try
        {
            var profile = await _candidateService.CreateProfileAsync(userId, dto);
            return CreatedAtAction(nameof(GetProfile), new { id = profile.Id }, CandidateService.MapToDto(profile));
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpGet("{id}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetProfile(Guid id)
    {
        var profile = await _candidateService.GetProfileByIdAsync(id);
        if (profile == null) return NotFound(new { message = "Profile not found." });

        return Ok(CandidateService.MapToDto(profile));
    }

    [HttpGet]
    public async Task<IActionResult> GetMyProfile()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized(new { message = "Invalid user token." });

        var profile = await _candidateService.GetProfileByUserIdAsync(userId);
        if (profile == null)
            return NoContent();

        return Ok(CandidateService.MapToDto(profile));
    }

    [HttpGet("all")]
    [AllowAnonymous]
    public async Task<IActionResult> GetAllCandidates(
        [FromQuery] string? q = null,
        [FromQuery] string[]? beliefs = null,
        [FromQuery] Guid? electionId = null,
        [FromQuery] string? scope = null,
        [FromQuery] string? position = null,
        [FromQuery] Guid? partyId = null)
    {
        var hasFilters = !string.IsNullOrWhiteSpace(q)
            || (beliefs is { Length: > 0 })
            || electionId.HasValue
            || !string.IsNullOrWhiteSpace(scope)
            || !string.IsNullOrWhiteSpace(position)
            || partyId.HasValue;

        var filter = hasFilters
            ? new CandidateFilterDto
            {
                Query = q,
                Beliefs = beliefs?.ToList(),
                ElectionId = electionId,
                Scope = scope,
                Position = position,
                PartyId = partyId
            }
            : null;

        var candidates = await _candidateService.GetAllCandidatesAsync(filter);
        return Ok(candidates);
    }

    [HttpGet("isCandidate")]
    public async Task<IActionResult> IsCandidate()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized(new { message = "Invalid user token." });

        var isCandidate = await _candidateService.IsCandidateAsync(userId);
        return Ok(new { isCandidate });
    }

    [HttpPut]
    public async Task<IActionResult> UpdateProfile([FromBody] CandidateDto dto)
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized(new { message = "Invalid user token." });

        try
        {
            var updatedProfile = await _candidateService.UpdateProfileAsync(userId, dto);
            return Ok(CandidateService.MapToDto(updatedProfile));
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { message = "Profile not found." });
        }
    }

    [HttpDelete]
    public async Task<IActionResult> DeleteProfile()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized(new { message = "Invalid user token." });

        try
        {
            await _candidateService.DeleteProfileAsync(userId);
            return Ok(new { message = "Profile deleted successfully." });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { message = "Profile not found." });
        }
    }
}
