using Microsoft.AspNetCore.SignalR;
using SmartDesk.API.Hubs;
using SmartDesk.Application.DTOs;
using SmartDesk.Application.Interfaces;

namespace SmartDesk.API.Services;

// Adapter: bridges INotificationHub (Application) → SignalR IHubContext (API)
public class SignalRNotificationHub : INotificationHub
{
    private readonly IHubContext<NotificationHub> _hubContext;

    public SignalRNotificationHub(IHubContext<NotificationHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public async Task SendToUserAsync(Guid userId, NotificationResponse notification)
    {
        await _hubContext.Clients.Group(userId.ToString())
            .SendAsync("ReceiveNotification", notification);
    }
}
