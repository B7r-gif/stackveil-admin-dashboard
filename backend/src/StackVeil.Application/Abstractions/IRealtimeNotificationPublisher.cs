using StackVeil.Application.DTOs;

namespace StackVeil.Application.Abstractions;

public interface IRealtimeNotificationPublisher
{
    Task PublishAsync(Guid userId, NotificationDto notification, CancellationToken cancellationToken);
}
