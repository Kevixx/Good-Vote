using System.Security.Cryptography;
using System.Text;
using Backend.Core.DTOs;
using Backend.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

/// <summary>
/// Internal service-to-service ingestion endpoint used exclusively by the standalone
/// nightly IngestionWorker (3rd service). Protected by a constant-time X-Ingestion-Key
/// secret so regular users and untrusted third parties cannot publish records.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class IngestionController : ControllerBase
{
    public const string IngestionKeyHeader = "X-Ingestion-Key";

    private readonly IIngestionService _ingestionService;
    private readonly IConfiguration _configuration;

    public IngestionController(IIngestionService ingestionService, IConfiguration configuration)
    {
        _ingestionService = ingestionService;
        _configuration = configuration;
    }

    [HttpPost("sync")]
    [AllowAnonymous]
    public async Task<IActionResult> SyncBatch([FromBody] IngestCivicBatchDto batch)
    {
        var configuredKey = _configuration["Ingestion:ApiKey"];
        var providedKey = Request.Headers[IngestionKeyHeader].FirstOrDefault();

        if (!IsValidIngestionKey(configuredKey, providedKey))
        {
            return Unauthorized(new { message = "Valid X-Ingestion-Key is required for civic ingestion." });
        }

        try
        {
            var result = await _ingestionService.IngestBatchAsync(batch);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    private static bool IsValidIngestionKey(string? configuredKey, string? providedKey)
    {
        if (string.IsNullOrWhiteSpace(configuredKey) || string.IsNullOrWhiteSpace(providedKey))
            return false;

        var expectedBytes = Encoding.UTF8.GetBytes(configuredKey.Trim());
        var actualBytes = Encoding.UTF8.GetBytes(providedKey.Trim());

        return expectedBytes.Length == actualBytes.Length
            && CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes);
    }
}
