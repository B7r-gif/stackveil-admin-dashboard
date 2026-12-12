using Microsoft.EntityFrameworkCore;
using StackVeil.Domain.Entities;

namespace StackVeil.Application.Abstractions;

public interface IStackVeilDbContext
{
    DbSet<AuditLog> AuditLogs { get; }
    DbSet<Client> Clients { get; }
    DbSet<Invoice> Invoices { get; }
    DbSet<Notification> Notifications { get; }
    DbSet<Permission> Permissions { get; }
    DbSet<Project> Projects { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<Role> Roles { get; }
    DbSet<RolePermission> RolePermissions { get; }
    DbSet<Sprint> Sprints { get; }
    DbSet<TaskItem> TaskItems { get; }
    DbSet<TeamMember> TeamMembers { get; }
    DbSet<Ticket> Tickets { get; }
    DbSet<User> Users { get; }
    DbSet<UserRole> UserRoles { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
