using SmartDesk.Application.DTOs;

namespace SmartDesk.Application.Interfaces;

// Thin abstraction so Infrastructure can push to SignalR without referencing the API project
public interface INotificationHub
{
    Task SendToUserAsync(Guid userId, NotificationResponse notification);
}
