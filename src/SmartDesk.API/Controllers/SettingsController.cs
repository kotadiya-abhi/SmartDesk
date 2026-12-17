using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartDesk.Application.Interfaces;
using SmartDesk.Domain.Constants;

namespace SmartDesk.API.Controllers;

[ApiController]
[Route("api/settings")]
[Authorize(Roles = Roles.Admin)]
public class SettingsController(ISettingsService settings) : ControllerBase
{
    [HttpGet("auto-assign")]
    public IActionResult GetAutoAssign() =>
        Ok(new { enabled = settings.AutoAssignEnabled });

    [HttpPut("auto-assign")]
    public IActionResult SetAutoAssign([FromBody] SetAutoAssignRequest req)
    {
        settings.SetAutoAssign(req.Enabled);
        return Ok(new { enabled = settings.AutoAssignEnabled });
    }
}

public record SetAutoAssignRequest(bool Enabled);
