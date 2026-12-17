using SmartDesk.Application.DTOs;
using SmartDesk.Domain.Enums;

namespace SmartDesk.Application.Interfaces;

public interface INotificationService
{
    Task SendAsync(Guid userId, string title, string message, NotificationType type);
    Task<List<NotificationResponse>> GetForUserAsync(Guid userId);
    Task MarkReadAsync(Guid notificationId, Guid userId);
    Task MarkAllReadAsync(Guid userId);
}
