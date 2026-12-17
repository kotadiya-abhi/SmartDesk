using Microsoft.EntityFrameworkCore;
using SmartDesk.Application.DTOs;
using SmartDesk.Application.Interfaces;
using SmartDesk.Domain.Constants;
using SmartDesk.Domain.Entities;
using SmartDesk.Domain.Enums;
using SmartDesk.Infrastructure.Data;

namespace SmartDesk.Infrastructure.Services;

public class TicketService : ITicketService
{
    private readonly AppDbContext _db;
    private readonly IMLService _mlService;
    private readonly INotificationService _notifications;
    private readonly ISettingsService _settings;
    private readonly IEmailService _email;

    public TicketService(AppDbContext db, IMLService mlService,
        INotificationService notifications, ISettingsService settings, IEmailService email)
    {
        _db = db;
        _mlService = mlService;
        _notifications = notifications;
        _settings = settings;
        _email = email;
    }

    public async Task<PagedResult<TicketResponse>> GetAllAsync(
        TicketListRequest request, Guid userId, string role)
    {
        var query = _db.Tickets
            .Include(t => t.CreatedBy)
            .Include(t => t.AssignedTo)
            .AsQueryable();

        if (role == Roles.User)
            query = query.Where(t => t.CreatedById == userId);

        // Agents see their assigned tickets AND all unassigned tickets (so they can pick them up)
        if (role == Roles.Agent)
            query = query.Where(t => t.AssignedToId == userId || t.AssignedToId == null);

        if (request.Unassigned == true)
            query = query.Where(t => t.AssignedToId == null);

        if (request.Status.HasValue)
            query = query.Where(t => t.Status == request.Status);

        if (request.Category.HasValue)
            query = query.Where(t => t.Category == request.Category);

        if (request.Priority.HasValue)
            query = query.Where(t => t.Priority == request.Priority);

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim().ToLower();
            query = query.Where(t =>
                t.Title.ToLower().Contains(term) ||
                t.Description.ToLower().Contains(term));
        }

        var totalCount = await query.CountAsync();

        var tickets = await query
            .OrderByDescending(t => t.CreatedAt)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync();

        return new PagedResult<TicketResponse>
        {
            Items = tickets.Select(MapToResponse).ToList(),
            TotalCount = totalCount,
            Page = request.Page,
            PageSize = request.PageSize
        };
    }

    public async Task<TicketResponse> GetByIdAsync(Guid id, Guid userId, string role)
    {
        var ticket = await _db.Tickets
            .Include(t => t.CreatedBy)
            .Include(t => t.AssignedTo)
            .Include(t => t.Comments)
                .ThenInclude(c => c.User)
            .FirstOrDefaultAsync(t => t.Id == id)
            ?? throw new Exception("Ticket not found.");

        if (role == Roles.User && ticket.CreatedById != userId)
            throw new Exception("Access denied.");

        // Agents can open their assigned tickets OR any unassigned ticket
        if (role == Roles.Agent && ticket.AssignedToId != userId && ticket.AssignedToId != null)
            throw new Exception("Access denied.");

        var response = MapToResponse(ticket);

        response.Comments = ticket.Comments
            .Where(c => role != Roles.User || !c.IsInternal)
            .OrderBy(c => c.CreatedAt)
            .Select(c => new CommentResponse
            {
                Id = c.Id,
                Message = c.Message,
                WrittenBy = c.User.FullName,
                IsInternal = c.IsInternal,
                CreatedAt = c.CreatedAt
            }).ToList();

        return response;
    }

    public async Task<TicketResponse> CreateAsync(CreateTicketRequest request, Guid createdById)
    {
        // ML prediction
        var inputText = $"{request.Title} {request.Description}";
        var predictedCategory = _mlService.PredictCategory(inputText);
        var predictedPriority = _mlService.PredictPriority(inputText);

        Enum.TryParse<TicketCategory>(predictedCategory, out var category);
        Enum.TryParse<TicketPriority>(predictedPriority, out var priority);

        // Auto-assign only when the admin has enabled it
        User? agent = null;
        if (_settings.AutoAssignEnabled)
        {
            agent = await _db.Users
                .Where(u => u.Role == Roles.Agent && u.IsActive)
                .OrderBy(u => u.AssignedTickets
                    .Count(t => t.Status == TicketStatus.Open ||
                                t.Status == TicketStatus.InProgress))
                .FirstOrDefaultAsync();
        }

        var ticket = new Ticket
        {
            Title = request.Title,
            Description = request.Description,
            CreatedById = createdById,
            AssignedToId = agent?.Id,
            Category = category,
            Priority = priority
        };

        _db.Tickets.Add(ticket);
        await _db.SaveChangesAsync();

        if (agent is not null)
        {
            await _notifications.SendAsync(
                agent.Id,
                "New Ticket Assigned",
                $"Ticket \"{ticket.Title}\" has been auto-assigned to you.",
                NotificationType.TicketAssigned);

            await _email.SendAsync(
                agent.Email, agent.FullName,
                $"[SmartDesk] New ticket assigned: {ticket.Title}",
                EmailTemplates.TicketAssigned(agent.FullName, ticket.Title, ticket.Id));
        }

        return await GetByIdAsync(ticket.Id, createdById, Roles.Admin);
    }

    public async Task<TicketResponse> UpdateStatusAsync(
        Guid id, UpdateTicketStatusRequest request, Guid userId, string role)
    {
        var ticket = await _db.Tickets.FindAsync(id)
            ?? throw new Exception("Ticket not found.");

        // Agents can open their assigned tickets OR any unassigned ticket
        if (role == Roles.Agent && ticket.AssignedToId != userId && ticket.AssignedToId != null)
            throw new Exception("Access denied.");

        if (role == Roles.User)
            throw new Exception("Users cannot update ticket status.");

        ticket.Status = request.Status;
        ticket.UpdatedAt = DateTime.UtcNow;

        if (request.Status == TicketStatus.Resolved)
            ticket.ResolvedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        // Reload full ticket for notification context
        var fullTicket = await _db.Tickets
            .Include(t => t.CreatedBy)
            .FirstOrDefaultAsync(t => t.Id == id);

        // Notify the ticket creator of the status change
        if (fullTicket is not null)
        {
            await _notifications.SendAsync(
                fullTicket.CreatedById,
                "Ticket Status Updated",
                $"Your ticket \"{fullTicket.Title}\" status changed to {request.Status}.",
                NotificationType.StatusChanged);

            await _email.SendAsync(
                fullTicket.CreatedBy!.Email, fullTicket.CreatedBy.FullName,
                $"[SmartDesk] Ticket status updated: {fullTicket.Title}",
                EmailTemplates.StatusChanged(fullTicket.CreatedBy.FullName, fullTicket.Title, request.Status.ToString(), fullTicket.Id));
        }

        return await GetByIdAsync(id, userId, Roles.Admin);
    }

    public async Task<TicketResponse> AssignAsync(Guid ticketId, Guid agentId)
    {
        var ticket = await _db.Tickets.FindAsync(ticketId)
            ?? throw new Exception("Ticket not found.");

        var agent = await _db.Users.FindAsync(agentId)
            ?? throw new Exception("Agent not found.");

        if (agent.Role != Roles.Agent)
            throw new Exception("Selected user is not an agent.");

        ticket.AssignedToId = agentId;
        ticket.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        // Notify the agent they've been assigned
        await _notifications.SendAsync(
            agentId,
            "Ticket Assigned to You",
            $"Ticket \"{ticket.Title}\" has been assigned to you by an admin.",
            NotificationType.TicketAssigned);

        await _email.SendAsync(
            agent.Email, agent.FullName,
            $"[SmartDesk] Ticket assigned to you: {ticket.Title}",
            EmailTemplates.TicketAssigned(agent.FullName, ticket.Title, ticket.Id));

        return await GetByIdAsync(ticketId, agentId, Roles.Admin);
    }

    private static TicketResponse MapToResponse(Ticket ticket) => new()
    {
        Id = ticket.Id,
        Title = ticket.Title,
        Description = ticket.Description,
        Status = ticket.Status.ToString(),
        Category = ticket.Category.ToString(),
        Priority = ticket.Priority.ToString(),
        CreatedBy = ticket.CreatedBy?.FullName ?? string.Empty,
        AssignedTo = ticket.AssignedTo?.FullName,
        CreatedAt = ticket.CreatedAt,
        ResolvedAt = ticket.ResolvedAt
    };
}
