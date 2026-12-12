using StackVeil.Domain.Common;
using StackVeil.Domain.Enums;

namespace StackVeil.Domain.Entities;

public sealed class Sprint : AuditableEntity
{
    public Guid ProjectId { get; set; }
    public Project Project { get; set; } = null!;
    public string Name { get; set; } = string.Empty;
    public string? Goal { get; set; }
    public SprintStatus Status { get; set; } = SprintStatus.Planned;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public ICollection<TaskItem> Tasks { get; set; } = new List<TaskItem>();
}
