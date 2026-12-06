using Backend.Core.Extensions;
using Backend.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class AuditController : ControllerBase
{
    private readonly IAuditService _auditService;

    public AuditController(IAuditService auditService)
    {
        _auditService = auditService;
    }

    /// <summary>
    /// Returns the authenticated user's own immutable ISO/IEC 27001 audit trail (scoped strictly to JWT sub).
    /// </summary>
    [HttpGet("mine")]
    public async Task<IActionResult> GetMyAuditTrail([FromQuery] int limit = 50)
    {
        if (!User.TryGetUserId(out var userId))
            return Unauthorized(new { message = "Invalid user token." });

        var logs = await _auditService.GetMyAuditTrailAsync(userId, limit);
        return Ok(logs);
    }
}
