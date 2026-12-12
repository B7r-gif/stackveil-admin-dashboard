using StackVeil.Domain.Common;

namespace StackVeil.Domain.Entities;

public sealed class Notification : Entity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public string NotificationType { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string? ActionUrl { get; set; }
    public DateTimeOffset? ReadAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
