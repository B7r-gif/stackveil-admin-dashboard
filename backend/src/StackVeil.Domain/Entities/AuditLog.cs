using System.Text.Json;
using StackVeil.Domain.Common;

namespace StackVeil.Domain.Entities;

public sealed class AuditLog : Entity
{
    public Guid? ActorUserId { get; set; }
    public User? ActorUser { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public Guid? EntityId { get; set; }
    public DateTimeOffset OccurredAt { get; set; } = DateTimeOffset.UtcNow;
    public Guid? RequestId { get; set; }
    public System.Net.IPAddress? SourceIp { get; set; }
    public string? UserAgent { get; set; }
    public JsonDocument Details { get; set; } = JsonDocument.Parse("{}");
}
