using Microsoft.AspNetCore.SignalR;
using StackVeil.API.Hubs;
using StackVeil.Application.Abstractions;
using StackVeil.Application.DTOs;

namespace StackVeil.API.Hubs;

public sealed class SignalRNotificationPublisher(IHubContext<NotificationHub> hubContext)
    : IRealtimeNotificationPublisher
{
    public Task PublishAsync(Guid userId, NotificationDto notification, CancellationToken cancellationToken) =>
        hubContext.Clients.User(userId.ToString())
            .SendAsync("notification", notification, cancellationToken);
}
