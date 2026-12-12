using StackVeil.Domain.Common;
using StackVeil.Domain.Enums;

namespace StackVeil.Domain.Entities;

public sealed class Ticket : AuditableEntity
{
    public long TicketNumber { get; set; }
    public Guid ProjectId { get; set; }
    public Project Project { get; set; } = null!;
    public Guid? ClientId { get; set; }
    public Client? Client { get; set; }
    public Guid? ReportedByUserId { get; set; }
    public User? ReportedByUser { get; set; }
    public Guid? AssigneeUserId { get; set; }
    public User? AssigneeUser { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public TicketStatus Status { get; set; } = TicketStatus.Open;
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;
    public DateTimeOffset? ResolvedAt { get; set; }
}
