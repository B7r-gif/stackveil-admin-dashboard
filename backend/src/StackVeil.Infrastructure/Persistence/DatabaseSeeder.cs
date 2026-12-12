using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using StackVeil.Domain.Common;
using StackVeil.Domain.Entities;
using StackVeil.Domain.Enums;
using StackVeil.Infrastructure.Identity;

namespace StackVeil.Infrastructure.Persistence;

public sealed class DatabaseSeeder(
    StackVeilDbContext database,
    IPasswordHasher<User> passwordHasher,
    IOptions<DemoSeedOptions> demoSeedOptions)
{
    private static readonly IReadOnlyDictionary<string, string[]> RolePermissions =
        new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            [RoleKeys.Admin] =
            [
                PermissionKeys.DashboardRead, PermissionKeys.UsersRead, PermissionKeys.UsersManage,
                PermissionKeys.ProjectsRead, PermissionKeys.ProjectsManage, PermissionKeys.ClientsRead,
                PermissionKeys.ClientsManage, PermissionKeys.TasksRead, PermissionKeys.TasksManage,
                PermissionKeys.TicketsRead, PermissionKeys.TicketsManage, PermissionKeys.InvoicesRead,
                PermissionKeys.InvoicesManage, PermissionKeys.AuditRead
            ],
            [RoleKeys.Manager] =
            [
                PermissionKeys.DashboardRead, PermissionKeys.UsersRead, PermissionKeys.ProjectsRead,
                PermissionKeys.ProjectsManage, PermissionKeys.ClientsRead, PermissionKeys.ClientsManage,
                PermissionKeys.TasksRead, PermissionKeys.TasksManage, PermissionKeys.TicketsRead,
                PermissionKeys.TicketsManage, PermissionKeys.InvoicesRead, PermissionKeys.InvoicesManage,
                PermissionKeys.AuditRead
            ],
            [RoleKeys.Developer] =
            [
                PermissionKeys.DashboardRead, PermissionKeys.ProjectsRead, PermissionKeys.TasksRead,
                PermissionKeys.TasksManage, PermissionKeys.TicketsRead, PermissionKeys.TicketsManage,
                PermissionKeys.ClientsRead, PermissionKeys.InvoicesRead
            ],
            [RoleKeys.Viewer] =
            [
                PermissionKeys.DashboardRead, PermissionKeys.UsersRead, PermissionKeys.ProjectsRead,
                PermissionKeys.ClientsRead, PermissionKeys.TasksRead, PermissionKeys.TicketsRead,
                PermissionKeys.InvoicesRead
            ]
        };

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        await SeedRolesAndPermissionsAsync(cancellationToken);
        if (!demoSeedOptions.Value.Enabled)
        {
            return;
        }

        if (!string.Equals(
                Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"),
                "Development",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Demo seed data can only be enabled in Development.");
        }

        var seed = demoSeedOptions.Value;
        if (string.IsNullOrWhiteSpace(seed.AdminEmail) || string.IsNullOrWhiteSpace(seed.AdminPassword))
        {
            throw new InvalidOperationException(
                "DemoSeed:AdminEmail and DemoSeed:AdminPassword must be configured when demo seeding is enabled.");
        }

        var admin = await SeedAdminAsync(seed, cancellationToken);
        await SeedSampleWorkspaceAsync(admin, cancellationToken);
    }

    private async Task SeedRolesAndPermissionsAsync(CancellationToken cancellationToken)
    {
        var roleNames = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [RoleKeys.Admin] = "Admin",
            [RoleKeys.Manager] = "Manager",
            [RoleKeys.Developer] = "Developer",
            [RoleKeys.Viewer] = "Viewer"
        };
        var roles = await database.Roles.ToListAsync(cancellationToken);
        foreach (var (key, name) in roleNames)
        {
            if (roles.All(role => role.RoleKey != key))
            {
                var role = new Role { RoleKey = key, DisplayName = name };
                database.Roles.Add(role);
                roles.Add(role);
            }
        }

        var permissionDescriptions = PermissionDescriptions();
        var permissions = await database.Permissions.ToListAsync(cancellationToken);
        foreach (var (key, description) in permissionDescriptions)
        {
            if (permissions.All(permission => permission.PermissionKey != key))
            {
                var permission = new Permission { PermissionKey = key, Description = description };
                database.Permissions.Add(permission);
                permissions.Add(permission);
            }
        }

        await database.SaveChangesAsync(cancellationToken);
        foreach (var (roleKey, permissionKeys) in RolePermissions)
        {
            var roleId = roles.Single(role => role.RoleKey == roleKey).Id;
            foreach (var permissionKey in permissionKeys)
            {
                var permissionId = permissions.Single(permission => permission.PermissionKey == permissionKey).Id;
                var exists = await database.RolePermissions.AnyAsync(
                    item => item.RoleId == roleId && item.PermissionId == permissionId,
                    cancellationToken);
                if (!exists)
                {
                    database.RolePermissions.Add(new RolePermission
                    {
                        RoleId = roleId,
                        PermissionId = permissionId
                    });
                }
            }
        }

        await database.SaveChangesAsync(cancellationToken);
    }

    private async Task<User> SeedAdminAsync(DemoSeedOptions seed, CancellationToken cancellationToken)
    {
        var normalizedEmail = seed.AdminEmail.Trim().ToUpperInvariant();
        var admin = await database.Users.Include(user => user.Roles)
            .ThenInclude(userRole => userRole.Role)
            .SingleOrDefaultAsync(user => user.EmailNormalized == normalizedEmail, cancellationToken);
        if (admin is null)
        {
            admin = new User
            {
                Email = seed.AdminEmail.Trim(),
                EmailNormalized = normalizedEmail,
                DisplayName = "StackVeil Admin",
                IsActive = true
            };
            admin.PasswordHash = passwordHasher.HashPassword(admin, seed.AdminPassword);
            database.Users.Add(admin);
            await database.SaveChangesAsync(cancellationToken);
        }

        var adminRole = await database.Roles.SingleAsync(role => role.RoleKey == RoleKeys.Admin, cancellationToken);
        if (!admin.Roles.Any(userRole => userRole.RoleId == adminRole.Id))
        {
            database.UserRoles.Add(new UserRole { UserId = admin.Id, RoleId = adminRole.Id });
            await database.SaveChangesAsync(cancellationToken);
        }

        return admin;
    }

    private async Task SeedSampleWorkspaceAsync(User admin, CancellationToken cancellationToken)
    {
        if (await database.Clients.AnyAsync(cancellationToken))
        {
            return;
        }

        var client = new Client
        {
            Id = StableId("demo-client"),
            Name = "Northstar Labs",
            CompanyName = "Northstar Labs",
            PrimaryContactName = "Avery Morgan",
            PrimaryContactEmail = "avery@example.test",
            Status = ClientStatus.Active
        };
        var project = new Project
        {
            Id = StableId("demo-project"),
            ClientId = client.Id,
            OwnerUserId = admin.Id,
            ProjectCode = "NORTH-01",
            Name = "Customer Portal",
            Description = "A sample project for local dashboard development.",
            Status = ProjectStatus.Active,
            StartDate = DateOnly.FromDateTime(DateTime.UtcNow.Date),
            TargetEndDate = DateOnly.FromDateTime(DateTime.UtcNow.Date.AddDays(45))
        };
        var sprint = new Sprint
        {
            Id = StableId("demo-sprint"),
            ProjectId = project.Id,
            Name = "Sprint 1",
            Goal = "Establish the first customer workflow.",
            Status = SprintStatus.Active,
            StartDate = DateOnly.FromDateTime(DateTime.UtcNow.Date),
            EndDate = DateOnly.FromDateTime(DateTime.UtcNow.Date.AddDays(13))
        };
        var task = new TaskItem
        {
            Id = StableId("demo-task"),
            ProjectId = project.Id,
            SprintId = sprint.Id,
            CreatedByUserId = admin.Id,
            Title = "Prepare initial dashboard",
            Description = "Sample task generated by the development seed.",
            Status = TaskItemStatus.InProgress,
            Priority = TaskPriority.High
        };
        var ticket = new Ticket
        {
            Id = StableId("demo-ticket"),
            ProjectId = project.Id,
            ClientId = client.Id,
            ReportedByUserId = admin.Id,
            Subject = "Sample support request",
            Description = "A sample support ticket for local development.",
            Status = TicketStatus.Open,
            Priority = TaskPriority.Medium
        };
        var invoice = new Invoice
        {
            Id = StableId("demo-invoice"),
            ClientId = client.Id,
            ProjectId = project.Id,
            InvoiceNumber = "DEMO-INV-001",
            Status = InvoiceStatus.Sent,
            CurrencyCode = "USD",
            Subtotal = 1200m,
            TaxAmount = 96m,
            TotalAmount = 1296m,
            IssuedAt = DateTimeOffset.UtcNow,
            DueDate = DateOnly.FromDateTime(DateTime.UtcNow.Date.AddDays(30))
        };
        var notification = new Notification
        {
            Id = StableId("demo-notification"),
            UserId = admin.Id,
            NotificationType = "project.created",
            Title = "Welcome to StackVeil",
            Body = "Your development workspace is ready.",
            ActionUrl = "/projects"
        };

        database.Clients.Add(client);
        database.Projects.Add(project);
        database.Sprints.Add(sprint);
        database.TaskItems.Add(task);
        database.Tickets.Add(ticket);
        database.Invoices.Add(invoice);
        database.Notifications.Add(notification);
        await database.SaveChangesAsync(cancellationToken);
    }

    private static IReadOnlyDictionary<string, string> PermissionDescriptions() =>
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [PermissionKeys.DashboardRead] = "View dashboard summary and reports.",
            [PermissionKeys.UsersRead] = "View user directory.",
            [PermissionKeys.UsersManage] = "Manage users and role assignments.",
            [PermissionKeys.ProjectsRead] = "View projects and project teams.",
            [PermissionKeys.ProjectsManage] = "Create and manage projects.",
            [PermissionKeys.ClientsRead] = "View clients.",
            [PermissionKeys.ClientsManage] = "Create and manage clients.",
            [PermissionKeys.TasksRead] = "View tasks and sprints.",
            [PermissionKeys.TasksManage] = "Create tasks and change task status.",
            [PermissionKeys.TicketsRead] = "View support tickets.",
            [PermissionKeys.TicketsManage] = "Create tickets and change ticket status.",
            [PermissionKeys.InvoicesRead] = "View invoices.",
            [PermissionKeys.InvoicesManage] = "Manage invoices.",
            [PermissionKeys.AuditRead] = "View the audit log."
        };

    private static Guid StableId(string value)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes($"StackVeil:{value}"));
        return new Guid(bytes.AsSpan(0, 16));
    }
}
