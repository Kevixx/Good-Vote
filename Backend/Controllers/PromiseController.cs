using Backend.Core.DTOs;
using Backend.Core.Extensions;
using Backend.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class PromiseController : ControllerBase
{
    private readonly IPromiseService _promiseService;

    public PromiseController(IPromiseService promiseService)
    {
        _promiseService = promiseService;
    }

    [HttpGet("candidate/{candidateId}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetCandidateScorecard(Guid candidateId)
    {
        var scorecard = await _promiseService.GetCandidateScorecardAsync(candidateId);
        return Ok(scorecard);
    }

    [HttpGet("mine")]
    public async Task<IActionResult> GetMyPromises()
    {
        if (!User.TryGetUserId(out var userId))
            return Unauthorized(new { message = "Invalid user token." });

        var promises = await _promiseService.GetMyPromisesAsync(userId);
        return Ok(promises);
    }

    [HttpPost]
    public async Task<IActionResult> CreatePromise([FromBody] CreatePromiseDto dto)
    {
        if (!User.TryGetUserId(out var userId))
            return Unauthorized(new { message = "Invalid user token." });

        try
        {
            var created = await _promiseService.CreatePromiseAsync(userId, dto);
            return CreatedAtAction(nameof(GetMyPromises), new { id = created.Id }, created);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(403, new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id}/status")]
    public async Task<IActionResult> UpdatePromiseStatus(Guid id, [FromBody] UpdatePromiseStatusDto dto)
    {
        if (!User.TryGetUserId(out var userId))
            return Unauthorized(new { message = "Invalid user token." });

        try
        {
            var updated = await _promiseService.UpdatePromiseStatusAsync(userId, id, dto);
            return Ok(updated);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(403, new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
