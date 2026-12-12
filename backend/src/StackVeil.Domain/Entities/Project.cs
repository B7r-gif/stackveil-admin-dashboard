using StackVeil.Domain.Common;
using StackVeil.Domain.Enums;

namespace StackVeil.Domain.Entities;

public sealed class Project : AuditableEntity
{
    public Guid? ClientId { get; set; }
    public Client? Client { get; set; }
    public Guid OwnerUserId { get; set; }
    public User OwnerUser { get; set; } = null!;
    public string ProjectCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public ProjectStatus Status { get; set; } = ProjectStatus.Planned;
    public DateOnly? StartDate { get; set; }
    public DateOnly? TargetEndDate { get; set; }
    public DateTimeOffset? ArchivedAt { get; set; }
    public ICollection<TeamMember> TeamMembers { get; set; } = new List<TeamMember>();
    public ICollection<Sprint> Sprints { get; set; } = new List<Sprint>();
    public ICollection<TaskItem> Tasks { get; set; } = new List<TaskItem>();
}
