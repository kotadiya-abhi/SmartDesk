using Microsoft.EntityFrameworkCore;
using SmartDesk.Application.DTOs;
using SmartDesk.Application.Interfaces;
using SmartDesk.Domain.Constants;
using SmartDesk.Domain.Entities;
using SmartDesk.Domain.Enums;
using SmartDesk.Infrastructure.Data;

namespace SmartDesk.Infrastructure.Services;

public class CommentService : ICommentService
{
    private readonly AppDbContext _db;
    private readonly INotificationService _notifications;
    private readonly IEmailService _email;

    public CommentService(AppDbContext db, INotificationService notifications, IEmailService email)
    {
        _db = db;
        _notifications = notifications;
        _email = email;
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

        var user = await _db.Users.FindAsync(userId);

        // Notify ticket creator (if someone else commented)
        if (ticket.CreatedById != userId && !comment.IsInternal)
        {
            await _notifications.SendAsync(
                ticket.CreatedById,
                "New Comment on Your Ticket",
                $"{user?.FullName} commented on your ticket \"{ticket.Title}\".",
                NotificationType.CommentAdded);

            var creator = await _db.Users.FindAsync(ticket.CreatedById);
            if (creator is not null)
                await _email.SendAsync(
                    creator.Email, creator.FullName,
                    $"[SmartDesk] New reply on your ticket: {ticket.Title}",
                    EmailTemplates.NewComment(creator.FullName, user?.FullName ?? "Someone",
                        ticket.Title, comment.Message, ticket.Id));
        }

        // Notify assigned agent (if someone else commented)
        if (ticket.AssignedToId.HasValue && ticket.AssignedToId != userId)
        {
            await _notifications.SendAsync(
                ticket.AssignedToId.Value,
                "New Comment on Assigned Ticket",
                $"{user?.FullName} commented on ticket \"{ticket.Title}\".",
                NotificationType.CommentAdded);

            var agent = await _db.Users.FindAsync(ticket.AssignedToId.Value);
            if (agent is not null)
                await _email.SendAsync(
                    agent.Email, agent.FullName,
                    $"[SmartDesk] New comment on assigned ticket: {ticket.Title}",
                    EmailTemplates.NewComment(agent.FullName, user?.FullName ?? "Someone",
                        ticket.Title, comment.Message, ticket.Id));
        }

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
