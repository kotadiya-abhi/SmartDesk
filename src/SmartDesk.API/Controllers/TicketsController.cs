using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartDesk.Application.DTOs;
using SmartDesk.Application.Interfaces;

namespace SmartDesk.API.Controllers;

[ApiController]
[Route("api/tickets")]
[Authorize]
public class TicketsController : ControllerBase
{
    private readonly ITicketService _ticketService;

    public TicketsController(ITicketService ticketService)
    {
        _ticketService = ticketService;
    }

    // GET /api/tickets
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] TicketListRequest request)
    {
        var userId = GetUserId();
        var role = GetRole();
        var result = await _ticketService.GetAllAsync(request, userId, role);
        return Ok(result);
    }

    // GET /api/tickets/{id}
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        try
        {
            var userId = GetUserId();
            var role = GetRole();
            var result = await _ticketService.GetByIdAsync(id, userId, role);
            return Ok(result);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // POST /api/tickets
    [HttpPost]
    [Authorize(Roles = "User")]
    public async Task<IActionResult> Create(CreateTicketRequest request)
    {
        try
        {
            var userId = GetUserId();
            var result = await _ticketService.CreateAsync(request, userId);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // PUT /api/tickets/{id}/assign  — Admin only
    [HttpPut("{id}/assign")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Assign(Guid id, [FromBody] AssignTicketRequest request)
    {
        try
        {
            var result = await _ticketService.AssignAsync(id, request.AgentId);
            return Ok(result);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // PUT /api/tickets/{id}/status
    [HttpPut("{id}/status")]
    [Authorize(Roles = "Agent,Admin")]
    public async Task<IActionResult> UpdateStatus(Guid id, UpdateTicketStatusRequest request)
    {
        try
        {
            var userId = GetUserId();
            var role = GetRole();
            var result = await _ticketService.UpdateStatusAsync(id, request, userId, role);
            return Ok(result);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    private Guid GetUserId() =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private string GetRole() =>
        User.FindFirstValue(ClaimTypes.Role)!;
}
