using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using StackVeil.Domain.Entities;
using StackVeil.Domain.Enums;

namespace StackVeil.Infrastructure.Persistence;

internal static class StackVeilEntityConfiguration
{
    public static void Configure(ModelBuilder model)
    {
        ConfigureRoles(model);
        ConfigureUsers(model);
        ConfigureRefreshTokens(model);
        ConfigureClients(model);
        ConfigureProjects(model);
        ConfigureTeamMembers(model);
        ConfigureSprints(model);
        ConfigureTasks(model);
        ConfigureTickets(model);
        ConfigureInvoices(model);
        ConfigureNotifications(model);
        ConfigureAuditLogs(model);
    }

    private static void ConfigureRoles(ModelBuilder model)
    {
        model.Entity<Role>(entity =>
        {
            entity.ToTable("roles", table => table.HasCheckConstraint(
                "ck_roles_key", "role_key IN ('admin', 'manager', 'developer', 'viewer')"));
            entity.HasKey(role => role.Id);
            entity.Property(role => role.RoleKey).HasMaxLength(32).IsRequired();
            entity.Property(role => role.DisplayName).HasMaxLength(80).IsRequired();
            entity.Property(role => role.CreatedAt).HasDefaultValueSql("now()");
            entity.HasIndex(role => role.RoleKey).IsUnique();
        });

        model.Entity<Permission>(entity =>
        {
            entity.ToTable("permissions");
            entity.HasKey(permission => permission.Id);
            entity.Property(permission => permission.PermissionKey).HasMaxLength(100).IsRequired();
            entity.Property(permission => permission.Description).HasMaxLength(300);
            entity.HasIndex(permission => permission.PermissionKey).IsUnique();
        });

        model.Entity<RolePermission>(entity =>
        {
            entity.ToTable("role_permissions");
            entity.HasKey(item => new { item.RoleId, item.PermissionId });
            entity.HasOne(item => item.Role).WithMany(role => role.RolePermissions)
                .HasForeignKey(item => item.RoleId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(item => item.Permission).WithMany(permission => permission.RolePermissions)
                .HasForeignKey(item => item.PermissionId).OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<UserRole>(entity =>
        {
            entity.ToTable("user_roles");
            entity.HasKey(item => new { item.UserId, item.RoleId });
            entity.HasIndex(item => item.RoleId).HasDatabaseName("ix_user_roles_role_id");
            entity.HasOne(item => item.User).WithMany(user => user.Roles)
                .HasForeignKey(item => item.UserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(item => item.Role).WithMany(role => role.UserRoles)
                .HasForeignKey(item => item.RoleId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(item => item.GrantedByUser).WithMany()
                .HasForeignKey(item => item.GrantedByUserId).OnDelete(DeleteBehavior.SetNull);
            entity.Property(item => item.GrantedAt).HasDefaultValueSql("now()");
        });
    }

    private static void ConfigureUsers(ModelBuilder model)
    {
        model.Entity<User>(entity =>
        {
            entity.ToTable("users", table => table.HasCheckConstraint(
                "ck_users_failed_access_count", "failed_access_count >= 0"));
            entity.Property(user => user.Email).HasMaxLength(320).IsRequired();
            entity.Property(user => user.EmailNormalized).HasMaxLength(320).IsRequired();
            entity.Property(user => user.DisplayName).HasMaxLength(160).IsRequired();
            entity.Property(user => user.PasswordHash).HasMaxLength(512).IsRequired();
            entity.Property(user => user.IsActive).HasDefaultValue(true);
            entity.Property(user => user.FailedAccessCount).HasDefaultValue((short)0);
            entity.Property(user => user.CreatedAt).HasDefaultValueSql("now()");
            entity.Property(user => user.UpdatedAt).HasDefaultValueSql("now()");
            entity.HasIndex(user => user.EmailNormalized).IsUnique();
        });
    }

    private static void ConfigureRefreshTokens(ModelBuilder model)
    {
        model.Entity<RefreshToken>(entity =>
        {
            entity.ToTable("refresh_tokens", table =>
            {
                table.HasCheckConstraint("ck_refresh_tokens_expiry", "expires_at > issued_at");
                table.HasCheckConstraint("ck_refresh_tokens_revoke_time", "revoked_at IS NULL OR revoked_at >= issued_at");
            });
            entity.Property(token => token.TokenHash).HasColumnType("char(64)").IsRequired();
            entity.Property(token => token.IssuedAt).HasDefaultValueSql("now()");
            entity.Property(token => token.ExpiresAt).IsRequired();
            entity.Property(token => token.UserAgent).HasMaxLength(512);
            entity.HasIndex(token => token.TokenHash).IsUnique();
            entity.HasIndex(token => new { token.UserId, token.ExpiresAt }).HasDatabaseName("ix_refresh_tokens_user_expiry");
            entity.HasIndex(token => token.UserId).HasDatabaseName("ix_refresh_tokens_active_user")
                .HasFilter("revoked_at IS NULL");
            entity.HasOne(token => token.User).WithMany(user => user.RefreshTokens)
                .HasForeignKey(token => token.UserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(token => token.ReplacedByToken).WithMany()
                .HasForeignKey(token => token.ReplacedByTokenId).OnDelete(DeleteBehavior.SetNull);
        });
    }

    private static void ConfigureClients(ModelBuilder model)
    {
        model.Entity<Client>(entity =>
        {
            entity.ToTable("clients", table => table.HasCheckConstraint(
                "ck_clients_status", "status IN ('active', 'inactive', 'prospect')"));
            entity.Property(client => client.Name).HasMaxLength(200).IsRequired();
            entity.Property(client => client.CompanyName).HasMaxLength(200);
            entity.Property(client => client.PrimaryContactName).HasMaxLength(160);
            entity.Property(client => client.PrimaryContactEmail).HasMaxLength(320);
            entity.Property(client => client.Phone).HasMaxLength(40);
            entity.Property(client => client.Status)
                .HasConversion(EnumConverter<ClientStatus>())
                .HasDefaultValue(ClientStatus.Active);
            entity.Property(client => client.CreatedAt).HasDefaultValueSql("now()");
            entity.Property(client => client.UpdatedAt).HasDefaultValueSql("now()");
            entity.HasIndex(client => client.Name).HasDatabaseName("ix_clients_name");
            entity.HasIndex(client => new { client.Status, client.Name }).HasDatabaseName("ix_clients_status_name");
        });
    }

    private static void ConfigureProjects(ModelBuilder model)
    {
        model.Entity<Project>(entity =>
        {
            entity.ToTable("projects", table =>
            {
                table.HasCheckConstraint(
                    "ck_projects_status",
                    "status IN ('planned', 'active', 'on_hold', 'completed', 'cancelled')");
                table.HasCheckConstraint(
                    "ck_projects_dates",
                    "target_end_date IS NULL OR start_date IS NULL OR target_end_date >= start_date");
            });
            entity.Property(project => project.ProjectCode).HasMaxLength(40).IsRequired();
            entity.Property(project => project.Name).HasMaxLength(200).IsRequired();
            entity.Property(project => project.Status)
                .HasConversion(EnumConverter<ProjectStatus>())
                .HasDefaultValue(ProjectStatus.Planned);
            entity.Property(project => project.CreatedAt).HasDefaultValueSql("now()");
            entity.Property(project => project.UpdatedAt).HasDefaultValueSql("now()");
            entity.HasIndex(project => project.ProjectCode).IsUnique();
            entity.HasIndex(project => new { project.ClientId, project.Status }).HasDatabaseName("ix_projects_client_status");
            entity.HasIndex(project => new { project.OwnerUserId, project.Status }).HasDatabaseName("ix_projects_owner_status");
            entity.HasIndex(project => new { project.Status, project.TargetEndDate })
                .HasDatabaseName("ix_projects_active_status").HasFilter("archived_at IS NULL");
            entity.HasOne(project => project.Client).WithMany(client => client.Projects)
                .HasForeignKey(project => project.ClientId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(project => project.OwnerUser).WithMany()
                .HasForeignKey(project => project.OwnerUserId).OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureSprints(ModelBuilder model)
    {
        model.Entity<Sprint>(entity =>
        {
            entity.ToTable("sprints", table =>
            {
                table.HasCheckConstraint(
                    "ck_sprints_status", "status IN ('planned', 'active', 'completed')");
                table.HasCheckConstraint("ck_sprints_dates", "end_date >= start_date");
            });
            entity.Property(sprint => sprint.Name).HasMaxLength(160).IsRequired();
            entity.Property(sprint => sprint.Status)
                .HasConversion(EnumConverter<SprintStatus>())
                .HasDefaultValue(SprintStatus.Planned);
            entity.Property(sprint => sprint.CreatedAt).HasDefaultValueSql("now()");
            entity.Property(sprint => sprint.UpdatedAt).HasDefaultValueSql("now()");
            entity.HasIndex(sprint => new { sprint.ProjectId, sprint.Name }).IsUnique();
            entity.HasIndex(sprint => new { sprint.ProjectId, sprint.Id }).IsUnique();
            entity.HasIndex(sprint => new { sprint.ProjectId, sprint.Status, sprint.StartDate, sprint.EndDate })
                .HasDatabaseName("ix_sprints_project_status_dates");
            entity.HasOne(sprint => sprint.Project).WithMany(project => project.Sprints)
                .HasForeignKey(sprint => sprint.ProjectId).OnDelete(DeleteBehavior.Cascade);
        });
    }

    private static void ConfigureTeamMembers(ModelBuilder model)
    {
        model.Entity<TeamMember>(entity =>
        {
            entity.ToTable("team_members");
            entity.Property(member => member.MemberRole).HasMaxLength(40).IsRequired();
            entity.Property(member => member.MemberRole).HasDefaultValue("member");
            entity.Property(member => member.JoinedAt).HasDefaultValueSql("now()");
            entity.HasIndex(member => new { member.ProjectId, member.UserId }).IsUnique();
            entity.HasIndex(member => new { member.UserId, member.ProjectId }).HasDatabaseName("ix_team_members_user");
            entity.HasOne(member => member.Project).WithMany(project => project.TeamMembers)
                .HasForeignKey(member => member.ProjectId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(member => member.User).WithMany()
                .HasForeignKey(member => member.UserId).OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureTasks(ModelBuilder model)
    {
        model.Entity<TaskItem>(entity =>
        {
            entity.ToTable("task_items", table =>
            {
                table.HasCheckConstraint("ck_task_items_status", "status IN ('todo', 'in_progress', 'blocked', 'done')");
                table.HasCheckConstraint("ck_task_items_priority", "priority IN ('low', 'medium', 'high', 'urgent')");
                table.HasCheckConstraint("ck_task_items_position", "position >= 0");
            });
            entity.Property(task => task.Title).HasMaxLength(240).IsRequired();
            entity.Property(task => task.Status)
                .HasConversion(EnumConverter<TaskItemStatus>())
                .HasDefaultValue(TaskItemStatus.Todo);
            entity.Property(task => task.Priority)
                .HasConversion(EnumConverter<TaskPriority>())
                .HasSentinel((TaskPriority)(-1))
                .HasDefaultValue(TaskPriority.Medium);
            entity.Property(task => task.Position).HasDefaultValue(0);
            entity.Property(task => task.CreatedAt).HasDefaultValueSql("now()");
            entity.Property(task => task.UpdatedAt).HasDefaultValueSql("now()");
            entity.HasIndex(task => new { task.ProjectId, task.Status, task.DueAt })
                .HasDatabaseName("ix_task_items_project_status_due");
            entity.HasIndex(task => new { task.AssigneeUserId, task.Status })
                .HasDatabaseName("ix_task_items_assignee_status");
            entity.HasIndex(task => new { task.SprintId, task.Status })
                .HasDatabaseName("ix_task_items_sprint_status");
            entity.HasOne(task => task.Project).WithMany(project => project.Tasks)
                .HasForeignKey(task => task.ProjectId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(task => task.Sprint).WithMany(sprint => sprint.Tasks)
                .HasForeignKey(task => task.SprintId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(task => task.AssigneeUser).WithMany()
                .HasForeignKey(task => task.AssigneeUserId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(task => task.CreatedByUser).WithMany()
                .HasForeignKey(task => task.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureTickets(ModelBuilder model)
    {
        model.Entity<Ticket>(entity =>
        {
            entity.ToTable("tickets", table =>
            {
                table.HasCheckConstraint("ck_tickets_status", "status IN ('new', 'open', 'in_progress', 'resolved', 'closed')");
                table.HasCheckConstraint("ck_tickets_priority", "priority IN ('low', 'medium', 'high', 'urgent')");
            });
            entity.Property(ticket => ticket.TicketNumber).UseIdentityAlwaysColumn();
            entity.Property(ticket => ticket.Subject).HasMaxLength(240).IsRequired();
            entity.Property(ticket => ticket.Description).IsRequired();
            entity.Property(ticket => ticket.Status)
                .HasConversion(EnumConverter<TicketStatus>())
                .HasSentinel((TicketStatus)(-1))
                .HasDefaultValue(TicketStatus.Open);
            entity.Property(ticket => ticket.Priority)
                .HasConversion(EnumConverter<TaskPriority>())
                .HasSentinel((TaskPriority)(-1))
                .HasDefaultValue(TaskPriority.Medium);
            entity.Property(ticket => ticket.CreatedAt).HasDefaultValueSql("now()");
            entity.Property(ticket => ticket.UpdatedAt).HasDefaultValueSql("now()");
            entity.HasIndex(ticket => ticket.TicketNumber).IsUnique();
            entity.HasIndex(ticket => new { ticket.ProjectId, ticket.Status, ticket.CreatedAt })
                .HasDatabaseName("ix_tickets_project_status_created");
            entity.HasIndex(ticket => new { ticket.ClientId, ticket.Status }).HasDatabaseName("ix_tickets_client_status");
            entity.HasIndex(ticket => new { ticket.AssigneeUserId, ticket.Status })
                .HasDatabaseName("ix_tickets_assignee_status");
            entity.HasOne(ticket => ticket.Project).WithMany()
                .HasForeignKey(ticket => ticket.ProjectId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(ticket => ticket.Client).WithMany()
                .HasForeignKey(ticket => ticket.ClientId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(ticket => ticket.ReportedByUser).WithMany()
                .HasForeignKey(ticket => ticket.ReportedByUserId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(ticket => ticket.AssigneeUser).WithMany()
                .HasForeignKey(ticket => ticket.AssigneeUserId).OnDelete(DeleteBehavior.SetNull);
        });
    }

    private static void ConfigureInvoices(ModelBuilder model)
    {
        model.Entity<Invoice>(entity =>
        {
            entity.ToTable("invoices", table =>
            {
                table.HasCheckConstraint("ck_invoices_status", "status IN ('draft', 'sent', 'paid', 'overdue', 'void')");
                table.HasCheckConstraint("ck_invoices_currency", "currency_code ~ '^[A-Z]{3}$'");
                table.HasCheckConstraint(
                    "ck_invoices_amounts",
                    "subtotal >= 0 AND tax_amount >= 0 AND total_amount >= 0 AND total_amount = subtotal + tax_amount");
            });
            entity.Property(invoice => invoice.InvoiceNumber).HasMaxLength(60).IsRequired();
            entity.Property(invoice => invoice.Status)
                .HasConversion(EnumConverter<InvoiceStatus>())
                .HasDefaultValue(InvoiceStatus.Draft);
            entity.Property(invoice => invoice.CurrencyCode).HasColumnType("char(3)").IsRequired();
            entity.Property(invoice => invoice.Subtotal).HasPrecision(14, 2);
            entity.Property(invoice => invoice.TaxAmount).HasPrecision(14, 2).HasDefaultValue(0m);
            entity.Property(invoice => invoice.TotalAmount).HasPrecision(14, 2);
            entity.Property(invoice => invoice.CreatedAt).HasDefaultValueSql("now()");
            entity.Property(invoice => invoice.UpdatedAt).HasDefaultValueSql("now()");
            entity.HasIndex(invoice => invoice.InvoiceNumber).IsUnique();
            entity.HasIndex(invoice => new { invoice.ClientId, invoice.Status, invoice.DueDate })
                .HasDatabaseName("ix_invoices_client_status_due");
            entity.HasIndex(invoice => invoice.ProjectId).HasDatabaseName("ix_invoices_project");
            entity.HasOne(invoice => invoice.Client).WithMany().HasForeignKey(invoice => invoice.ClientId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(invoice => invoice.Project).WithMany().HasForeignKey(invoice => invoice.ProjectId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }

    private static void ConfigureNotifications(ModelBuilder model)
    {
        model.Entity<Notification>(entity =>
        {
            entity.ToTable("notifications");
            entity.Property(notification => notification.NotificationType).HasMaxLength(60).IsRequired();
            entity.Property(notification => notification.Title).HasMaxLength(200).IsRequired();
            entity.Property(notification => notification.Body).IsRequired();
            entity.Property(notification => notification.ActionUrl).HasMaxLength(2048);
            entity.Property(notification => notification.CreatedAt).HasDefaultValueSql("now()");
            entity.HasIndex(notification => new { notification.UserId, notification.CreatedAt })
                .HasDatabaseName("ix_notifications_user_created");
            entity.HasIndex(notification => new { notification.UserId, notification.CreatedAt })
                .HasDatabaseName("ix_notifications_user_unread").HasFilter("read_at IS NULL");
            entity.HasOne(notification => notification.User).WithMany()
                .HasForeignKey(notification => notification.UserId).OnDelete(DeleteBehavior.Cascade);
        });
    }

    private static void ConfigureAuditLogs(ModelBuilder model)
    {
        model.Entity<AuditLog>(entity =>
        {
            entity.ToTable("audit_logs");
            entity.Property(log => log.Action).HasMaxLength(100).IsRequired();
            entity.Property(log => log.EntityType).HasMaxLength(100).IsRequired();
            entity.Property(log => log.UserAgent).HasMaxLength(512);
            entity.Property(log => log.OccurredAt).HasDefaultValueSql("now()");
            entity.Property(log => log.Details).HasColumnType("jsonb").HasDefaultValueSql("'{}'::jsonb").IsRequired();
            entity.HasIndex(log => log.OccurredAt).HasDatabaseName("ix_audit_logs_occurred_at");
            entity.HasIndex(log => new { log.ActorUserId, log.OccurredAt }).HasDatabaseName("ix_audit_logs_actor_time");
            entity.HasIndex(log => new { log.EntityType, log.EntityId, log.OccurredAt })
                .HasDatabaseName("ix_audit_logs_entity_time");
            entity.HasOne(log => log.ActorUser).WithMany()
                .HasForeignKey(log => log.ActorUserId).OnDelete(DeleteBehavior.SetNull);
        });
    }

    private static ValueConverter<TEnum, string> EnumConverter<TEnum>() where TEnum : struct, Enum =>
        new(
            value => ToDatabaseValue(value),
            value => FromDatabaseValue<TEnum>(value));

    private static string ToDatabaseValue<TEnum>(TEnum value) where TEnum : struct, Enum
    {
        var name = value.ToString();
        var result = new System.Text.StringBuilder(name.Length + 4);
        for (var index = 0; index < name.Length; index++)
        {
            var character = name[index];
            if (char.IsUpper(character) && index > 0)
            {
                result.Append('_');
            }

            result.Append(char.ToLowerInvariant(character));
        }

        return result.ToString();
    }

    private static TEnum FromDatabaseValue<TEnum>(string value) where TEnum : struct, Enum
    {
        var name = string.Concat(value.Split('_', StringSplitOptions.RemoveEmptyEntries)
            .Select(part => char.ToUpperInvariant(part[0]) + part[1..]));
        return Enum.Parse<TEnum>(name);
    }
}
