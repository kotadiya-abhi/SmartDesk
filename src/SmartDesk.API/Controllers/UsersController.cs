using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartDesk.Domain.Constants;
using SmartDesk.Infrastructure.Data;

namespace SmartDesk.API.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Roles = Roles.Admin)]
public class UsersController : ControllerBase
{
    private readonly AppDbContext _db;

    public UsersController(AppDbContext db)
    {
        _db = db;
    }

    // GET /api/users/agents — returns all active agents for the assign dropdown
    [HttpGet("agents")]
    public async Task<IActionResult> GetAgents()
    {
        var agents = await _db.Users
            .Where(u => u.Role == Roles.Agent && u.IsActive)
            .OrderBy(u => u.FirstName)
            .Select(u => new { u.Id, FullName = u.FirstName + " " + u.LastName })
            .ToListAsync();

        return Ok(agents);
    }
}
