using Backend.Core.DTOs;
using Backend.Core.Extensions;
using Backend.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Backend.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class NewsController : ControllerBase
{
    private readonly INewsService _newsService;
    private readonly ILawSummaryService _lawSummaryService;

    public NewsController(INewsService newsService, ILawSummaryService lawSummaryService)
    {
        _newsService = newsService;
        _lawSummaryService = lawSummaryService;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetNews(
        [FromQuery] string? scope = null,
        [FromQuery] string? country = null,
        [FromQuery] string? region = null,
        [FromQuery] string? city = null,
        [FromQuery] string? type = null,
        [FromQuery] Guid? candidateId = null,
        [FromQuery] Guid? electionId = null,
        [FromQuery] bool? promiseRelevantOnly = null)
    {
        var hasFilters = !string.IsNullOrWhiteSpace(scope)
            || !string.IsNullOrWhiteSpace(country)
            || !string.IsNullOrWhiteSpace(region)
            || !string.IsNullOrWhiteSpace(city)
            || !string.IsNullOrWhiteSpace(type)
            || candidateId.HasValue
            || electionId.HasValue
            || promiseRelevantOnly.HasValue;

        var filter = hasFilters
            ? new NewsFilterDto
            {
                Scope = scope,
                Country = country,
                Region = region,
                City = city,
                Type = type,
                CandidateProfileId = candidateId,
                ElectionId = electionId,
                PromiseRelevantOnly = promiseRelevantOnly
            }
            : null;

        var news = await _newsService.GetNewsAsync(filter);
        return Ok(news);
    }

    [HttpGet("scores")]
    [AllowAnonymous]
    public async Task<IActionResult> GetScoreboard()
    {
        var scoreboard = await _newsService.GetScoreboardAsync();
        return Ok(scoreboard);
    }

    [HttpPost]
    [Authorize(Policy = "OfficialPublisher")]
    public async Task<IActionResult> CreateNewsItem([FromBody] CreateNewsItemDto dto)
    {
        if (!User.TryGetUserId(out var userId))
            return Unauthorized(new { message = "Invalid user token." });

        try
        {
            var created = await _newsService.CreateNewsItemAsync(userId, dto);
            return CreatedAtAction(nameof(GetNews), new { id = created.Id }, created);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("{id}/react")]
    public async Task<IActionResult> ReactToNewsItem(Guid id, [FromBody] ReactToNewsItemDto dto)
    {
        if (!User.TryGetUserId(out var userId))
            return Unauthorized(new { message = "Invalid user token." });

        try
        {
            var updated = await _newsService.ReactToNewsItemAsync(userId, id, dto);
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

    [HttpPost("summarize-law")]
    [Authorize(Policy = "OfficialPublisher")]
    [EnableRateLimiting("ai-summarize")]
    public async Task<IActionResult> SummarizeLaw([FromBody] SummarizeLawRequestDto dto)
    {
        if (!User.TryGetUserId(out _))
            return Unauthorized(new { message = "Invalid user token." });

        try
        {
            var summary = await _lawSummaryService.SummarizeAsync(dto);
            return Ok(summary);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
