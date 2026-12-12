using StackVeil.Domain.Common;
using StackVeil.Domain.Enums;

namespace StackVeil.Domain.Entities;

public sealed class TaskItem : AuditableEntity
{
    public Guid ProjectId { get; set; }
    public Project Project { get; set; } = null!;
    public Guid? SprintId { get; set; }
    public Sprint? Sprint { get; set; }
    public Guid? AssigneeUserId { get; set; }
    public User? AssigneeUser { get; set; }
    public Guid CreatedByUserId { get; set; }
    public User CreatedByUser { get; set; } = null!;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public TaskItemStatus Status { get; set; } = TaskItemStatus.Todo;
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;
    public DateTimeOffset? DueAt { get; set; }
    public int Position { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
}
