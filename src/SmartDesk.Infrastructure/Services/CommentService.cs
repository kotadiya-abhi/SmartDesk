using Microsoft.EntityFrameworkCore;
using SmartDesk.Application.DTOs;
using SmartDesk.Application.Interfaces;
using SmartDesk.Domain.Constants;
using SmartDesk.Domain.Entities;
using SmartDesk.Infrastructure.Data;

namespace SmartDesk.Infrastructure.Services;

public class CommentService : ICommentService
{
    private readonly AppDbContext _db;

    public CommentService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<CommentResponse> AddAsync(
        Guid ticketId, AddCommentRequest request, Guid userId, string role)
    {
        // Verify ticket exists
        var ticket = await _db.Tickets.FindAsync(ticketId)
            ?? throw new Exception("Ticket not found.");

        // Users can only comment on their own tickets
        if (role == Roles.User && ticket.CreatedById != userId)
            throw new Exception("Access denied.");

        // Only agents and admins can post internal comments
        if (request.IsInternal && role == Roles.User)
            throw new Exception("Users cannot post internal comments.");

        var comment = new Comment
        {
            Message = request.Message,
            IsInternal = request.IsInternal,
            TicketId = ticketId,
            UserId = userId
        };

        _db.Comments.Add(comment);
        await _db.SaveChangesAsync();

        // Load user name for response
        var user = await _db.Users.FindAsync(userId);

        return new CommentResponse
        {
            Id = comment.Id,
            Message = comment.Message,
            IsInternal = comment.IsInternal,
            WrittenBy = user?.FullName ?? string.Empty,
            CreatedAt = comment.CreatedAt
        };
    }
}
