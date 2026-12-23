using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartDesk.Application.DTOs;
using SmartDesk.Application.Interfaces;
using SmartDesk.Domain.Constants;
using SmartDesk.Infrastructure.Data;

namespace SmartDesk.API.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Roles = Roles.Admin)]
public class UsersController : ControllerBase
{
    private readonly AppDbContext _db;

    private readonly IAuthService _authService;

    public UsersController(AppDbContext db, IAuthService authService)
    {
        _db = db;
        _authService = authService;
    }

    // POST /api/users/agents
    [HttpPost("agents")]
    public async Task<IActionResult> CreateAgent(CreateAgentRequest request)
    {
        try
        {
            var id = await _authService.CreateAgentAsync(request);
            return Ok(new { id });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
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
