using Microsoft.EntityFrameworkCore;
using SmartDesk.Application.DTOs;
using SmartDesk.Application.Interfaces;
using SmartDesk.Domain.Entities;
using SmartDesk.Domain.Enums;
using SmartDesk.Infrastructure.Data;

namespace SmartDesk.Infrastructure.Services;

public class NotificationService : INotificationService
{
    private readonly AppDbContext _db;
    private readonly INotificationHub _hub;

    public NotificationService(AppDbContext db, INotificationHub hub)
    {
        _db = db;
        _hub = hub;
    }

    public async Task SendAsync(Guid userId, string title, string message, NotificationType type)
    {
        // 1. Save to database so user sees it after refresh
        var notification = new Notification
        {
            Title = title,
            Message = message,
            IsRead = false,
            Type = type,
            UserId = userId
        };
        _db.Notifications.Add(notification);
        await _db.SaveChangesAsync();

        // 2. Push to the user in real time via SignalR
        await _hub.SendToUserAsync(userId, new NotificationResponse
        {
            Id = notification.Id,
            Title = title,
            Message = message,
            IsRead = false,
            Type = type,
            CreatedAt = notification.CreatedAt
        });
    }

    public async Task<List<NotificationResponse>> GetForUserAsync(Guid userId)
    {
        return await _db.Notifications
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt)
            .Select(n => new NotificationResponse
            {
                Id = n.Id,
                Title = n.Title,
                Message = n.Message,
                IsRead = n.IsRead,
                Type = n.Type,
                CreatedAt = n.CreatedAt
            })
            .ToListAsync();
    }

    public async Task MarkReadAsync(Guid notificationId, Guid userId)
    {
        var notification = await _db.Notifications
            .FirstOrDefaultAsync(n => n.Id == notificationId && n.UserId == userId)
            ?? throw new Exception("Notification not found.");

        notification.IsRead = true;
        await _db.SaveChangesAsync();
    }

    public async Task MarkAllReadAsync(Guid userId)
    {
        var unread = await _db.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .ToListAsync();

        foreach (var n in unread)
            n.IsRead = true;

        await _db.SaveChangesAsync();
    }
}
