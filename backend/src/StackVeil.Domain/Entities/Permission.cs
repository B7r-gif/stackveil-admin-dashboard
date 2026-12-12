using StackVeil.Domain.Common;

namespace StackVeil.Domain.Entities;

public sealed class Permission : Entity
{
    public string PermissionKey { get; set; } = string.Empty;
    public string? Description { get; set; }
    public ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
}
