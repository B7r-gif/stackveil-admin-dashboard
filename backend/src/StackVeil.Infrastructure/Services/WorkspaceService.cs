using Microsoft.EntityFrameworkCore;
using StackVeil.Application.Abstractions;
using StackVeil.Application.Common;
using StackVeil.Application.DTOs;
using StackVeil.Domain.Entities;
using StackVeil.Domain.Enums;

namespace StackVeil.Infrastructure.Services;

public sealed class WorkspaceService(
    IStackVeilDbContext database,
    IRealtimeNotificationPublisher notificationPublisher) : IWorkspaceService
{
    public Task<PageResult<ClientDto>> GetClientsAsync(PageRequest page, CancellationToken cancellationToken) =>
        ToPageAsync(
            database.Clients.AsNoTracking().OrderBy(client => client.Name)
                .Select(client => new ClientDto(
                    client.Id,
                    client.Name,
                    client.CompanyName,
                    client.PrimaryContactName,
                    client.PrimaryContactEmail,
                    client.Phone,
                    client.Status,
                    client.CreatedAt)),
            page,
            cancellationToken);

    public async Task<ClientDto> GetClientAsync(Guid id, CancellationToken cancellationToken) =>
        await database.Clients.AsNoTracking().Where(client => client.Id == id)
            .Select(client => new ClientDto(
                client.Id,
                client.Name,
                client.CompanyName,
                client.PrimaryContactName,
                client.PrimaryContactEmail,
                client.Phone,
                client.Status,
                client.CreatedAt))
            .SingleOrDefaultAsync(cancellationToken)
        ?? throw new ResourceNotFoundException("Client", id);

    public async Task<ClientDto> CreateClientAsync(
        ClientWriteDto request,
        Guid actorId,
        CancellationToken cancellationToken)
    {
        var client = new Client
        {
            Name = request.Name.Trim(),
            CompanyName = request.CompanyName?.Trim(),
            PrimaryContactName = request.PrimaryContactName?.Trim(),
            PrimaryContactEmail = request.PrimaryContactEmail?.Trim(),
            Phone = request.Phone?.Trim(),
            Status = request.Status,
            Notes = request.Notes?.Trim()
        };
        database.Clients.Add(client);
        AddAuditRecord(actorId, "client.created", "client", client.Id);
        await database.SaveChangesAsync(cancellationToken);
        return await GetClientAsync(client.Id, cancellationToken);
    }

    public Task<PageResult<ProjectDto>> GetProjectsAsync(PageRequest page, CancellationToken cancellationToken) =>
        ToPageAsync(
            ProjectProjection(database.Projects.AsNoTracking()
                .Where(project => project.ArchivedAt == null)
                .OrderByDescending(project => project.CreatedAt)),
            page,
            cancellationToken);

    public async Task<ProjectDto> GetProjectAsync(Guid id, CancellationToken cancellationToken) =>
        await ProjectProjection(database.Projects.AsNoTracking().Where(project => project.Id == id))
            .SingleOrDefaultAsync(cancellationToken)
        ?? throw new ResourceNotFoundException("Project", id);

    public async Task<ProjectDto> CreateProjectAsync(
        ProjectWriteDto request,
        Guid actorId,
        CancellationToken cancellationToken)
    {
        var ownerExists = await database.Users.AnyAsync(
            user => user.Id == request.OwnerUserId && user.IsActive,
            cancellationToken);
        if (!ownerExists)
        {
            throw new ResourceNotFoundException("Active owner", request.OwnerUserId);
        }

        if (request.ClientId is Guid clientId &&
            !await database.Clients.AnyAsync(client => client.Id == clientId, cancellationToken))
        {
            throw new ResourceNotFoundException("Client", clientId);
        }

        var projectCode = request.ProjectCode.Trim().ToUpperInvariant();
        if (await database.Projects.AnyAsync(
                project => project.ProjectCode == projectCode,
                cancellationToken))
        {
            throw new ConflictException("A project with this project code already exists.");
        }

        var project = new Project
        {
            ClientId = request.ClientId,
            OwnerUserId = request.OwnerUserId,
            ProjectCode = projectCode,
            Name = request.Name.Trim(),
            Description = request.Description?.Trim(),
            Status = request.Status,
            StartDate = request.StartDate,
            TargetEndDate = request.TargetEndDate
        };
        database.Projects.Add(project);
        AddAuditRecord(actorId, "project.created", "project", project.Id);
        await database.SaveChangesAsync(cancellationToken);
        return await GetProjectAsync(project.Id, cancellationToken);
    }

    public Task<PageResult<TeamMemberDto>> GetTeamMembersAsync(
        PageRequest page,
        CancellationToken cancellationToken) =>
        ToPageAsync(
            database.TeamMembers.AsNoTracking()
                .OrderBy(member => member.Project.Name)
                .ThenBy(member => member.User.DisplayName)
                .Select(member => new TeamMemberDto(
                    member.Id,
                    member.ProjectId,
                    member.Project.Name,
                    member.UserId,
                    member.User.DisplayName,
                    member.MemberRole,
                    member.JoinedAt)),
            page,
            cancellationToken);

    public Task<PageResult<SprintDto>> GetSprintsAsync(PageRequest page, CancellationToken cancellationToken) =>
        ToPageAsync(
            database.Sprints.AsNoTracking()
                .OrderByDescending(sprint => sprint.StartDate)
                .Select(sprint => new SprintDto(
                    sprint.Id,
                    sprint.ProjectId,
                    sprint.Project.Name,
                    sprint.Name,
                    sprint.Goal,
                    sprint.Status,
                    sprint.StartDate,
                    sprint.EndDate)),
            page,
            cancellationToken);

    public Task<PageResult<TaskItemDto>> GetTasksAsync(PageRequest page, CancellationToken cancellationToken) =>
        ToPageAsync(
            TaskProjection(database.TaskItems.AsNoTracking()
                .OrderBy(task => task.Status)
                .ThenBy(task => task.DueAt)),
            page,
            cancellationToken);

    public async Task<TaskItemDto> GetTaskAsync(Guid id, CancellationToken cancellationToken) =>
        await TaskProjection(database.TaskItems.AsNoTracking().Where(task => task.Id == id))
            .SingleOrDefaultAsync(cancellationToken)
        ?? throw new ResourceNotFoundException("Task", id);

    public async Task<TaskItemDto> CreateTaskAsync(
        TaskItemWriteDto request,
        Guid actorId,
        CancellationToken cancellationToken)
    {
        if (!await database.Projects.AnyAsync(project => project.Id == request.ProjectId, cancellationToken))
        {
            throw new ResourceNotFoundException("Project", request.ProjectId);
        }

        if (request.SprintId is Guid sprintId &&
            !await database.Sprints.AnyAsync(
                sprint => sprint.Id == sprintId && sprint.ProjectId == request.ProjectId,
                cancellationToken))
        {
            throw new ConflictException("The selected sprint does not belong to the selected project.");
        }

        if (request.AssigneeUserId is Guid assigneeId &&
            !await database.TeamMembers.AnyAsync(
                member => member.ProjectId == request.ProjectId &&
                          member.UserId == assigneeId &&
                          member.User.IsActive,
                cancellationToken))
        {
            throw new ConflictException("The assignee must be an active member of the selected project.");
        }

        var task = new TaskItem
        {
            ProjectId = request.ProjectId,
            SprintId = request.SprintId,
            AssigneeUserId = request.AssigneeUserId,
            CreatedByUserId = actorId,
            Title = request.Title.Trim(),
            Description = request.Description?.Trim(),
            Status = request.Status,
            Priority = request.Priority,
            DueAt = request.DueAt,
            CompletedAt = request.Status == TaskItemStatus.Done ? DateTimeOffset.UtcNow : null
        };
        database.TaskItems.Add(task);
        AddAuditRecord(actorId, "task.created", "task_item", task.Id);
        Notification? assignmentNotification = null;
        if (task.AssigneeUserId is Guid assignedUserId)
        {
            assignmentNotification = new Notification
            {
                UserId = assignedUserId,
                NotificationType = "task.assigned",
                Title = "A task was assigned to you",
                Body = task.Title,
                ActionUrl = $"/tasks/{task.Id}"
            };
            database.Notifications.Add(assignmentNotification);
        }

        await database.SaveChangesAsync(cancellationToken);
        if (assignmentNotification is not null)
        {
            await notificationPublisher.PublishAsync(
                assignmentNotification.UserId,
                ToNotificationDto(assignmentNotification),
                cancellationToken);
        }

        return await GetTaskAsync(task.Id, cancellationToken);
    }

    public async Task<TaskItemDto> UpdateTaskStatusAsync(
        Guid id,
        TaskItemStatusUpdateDto request,
        Guid actorId,
        CancellationToken cancellationToken)
    {
        var task = await database.TaskItems.SingleOrDefaultAsync(item => item.Id == id, cancellationToken)
            ?? throw new ResourceNotFoundException("Task", id);

        task.Status = request.Status;
        task.CompletedAt = request.Status == TaskItemStatus.Done
            ? task.CompletedAt ?? DateTimeOffset.UtcNow
            : null;
        AddAuditRecord(actorId, "task.status_changed", "task_item", task.Id);
        await database.SaveChangesAsync(cancellationToken);
        return await GetTaskAsync(id, cancellationToken);
    }

    public Task<PageResult<TicketDto>> GetTicketsAsync(PageRequest page, CancellationToken cancellationToken) =>
        ToPageAsync(
            TicketProjection(database.Tickets.AsNoTracking().OrderByDescending(ticket => ticket.CreatedAt)),
            page,
            cancellationToken);

    public async Task<TicketDto> GetTicketAsync(Guid id, CancellationToken cancellationToken) =>
        await TicketProjection(database.Tickets.AsNoTracking().Where(ticket => ticket.Id == id))
            .SingleOrDefaultAsync(cancellationToken)
        ?? throw new ResourceNotFoundException("Ticket", id);

    public async Task<TicketDto> CreateTicketAsync(
        TicketWriteDto request,
        Guid actorId,
        CancellationToken cancellationToken)
    {
        var project = await database.Projects.AsNoTracking()
            .Where(item => item.Id == request.ProjectId)
            .Select(item => new { item.Id, item.ClientId })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new ResourceNotFoundException("Project", request.ProjectId);

        if (request.ClientId is Guid clientId &&
            (!await database.Clients.AnyAsync(client => client.Id == clientId, cancellationToken) ||
             (project.ClientId is Guid projectClientId && projectClientId != clientId)))
        {
            throw new ConflictException("The ticket client must match the selected project's client.");
        }

        var ticket = new Ticket
        {
            ProjectId = request.ProjectId,
            ClientId = request.ClientId ?? project.ClientId,
            ReportedByUserId = actorId,
            Subject = request.Subject.Trim(),
            Description = request.Description.Trim(),
            Priority = request.Priority,
            Status = TicketStatus.Open
        };
        database.Tickets.Add(ticket);
        AddAuditRecord(actorId, "ticket.created", "ticket", ticket.Id);
        await database.SaveChangesAsync(cancellationToken);
        return await GetTicketAsync(ticket.Id, cancellationToken);
    }

    public async Task<TicketDto> UpdateTicketStatusAsync(
        Guid id,
        TicketStatusUpdateDto request,
        Guid actorId,
        CancellationToken cancellationToken)
    {
        var ticket = await database.Tickets.SingleOrDefaultAsync(item => item.Id == id, cancellationToken)
            ?? throw new ResourceNotFoundException("Ticket", id);

        ticket.Status = request.Status;
        ticket.ResolvedAt = request.Status is TicketStatus.Resolved or TicketStatus.Closed
            ? ticket.ResolvedAt ?? DateTimeOffset.UtcNow
            : null;
        AddAuditRecord(actorId, "ticket.status_changed", "ticket", ticket.Id);
        await database.SaveChangesAsync(cancellationToken);
        return await GetTicketAsync(id, cancellationToken);
    }

    public Task<PageResult<InvoiceDto>> GetInvoicesAsync(PageRequest page, CancellationToken cancellationToken) =>
        ToPageAsync(
            database.Invoices.AsNoTracking()
                .OrderByDescending(invoice => invoice.CreatedAt)
                .Select(invoice => new InvoiceDto(
                    invoice.Id,
                    invoice.ClientId,
                    invoice.Client.Name,
                    invoice.ProjectId,
                    invoice.Project == null ? null : invoice.Project.Name,
                    invoice.InvoiceNumber,
                    invoice.Status,
                    invoice.CurrencyCode,
                    invoice.Subtotal,
                    invoice.TaxAmount,
                    invoice.TotalAmount,
                    invoice.IssuedAt,
                    invoice.DueDate,
                    invoice.PaidAt)),
            page,
            cancellationToken);

    public async Task<InvoiceDto> CreateInvoiceAsync(
        InvoiceWriteDto request,
        Guid actorId,
        CancellationToken cancellationToken)
    {
        var clientExists = await database.Clients.AnyAsync(
            client => client.Id == request.ClientId,
            cancellationToken);
        if (!clientExists)
        {
            throw new ResourceNotFoundException("Client", request.ClientId);
        }

        if (request.ProjectId is Guid projectId)
        {
            var project = await database.Projects.AsNoTracking()
                .Where(item => item.Id == projectId)
                .Select(item => new { item.Id, item.ClientId })
                .SingleOrDefaultAsync(cancellationToken)
                ?? throw new ResourceNotFoundException("Project", projectId);

            if (project.ClientId is Guid projectClientId && projectClientId != request.ClientId)
            {
                throw new ConflictException("The invoice client must match the selected project's client.");
            }
        }

        var invoiceNumber = request.InvoiceNumber.Trim().ToUpperInvariant();
        if (await database.Invoices.AnyAsync(
                invoice => invoice.InvoiceNumber == invoiceNumber,
                cancellationToken))
        {
            throw new ConflictException("An invoice with this number already exists.");
        }

        var totalAmount = request.Subtotal + request.TaxAmount;
        if (totalAmount > 999_999_999_999.99m)
        {
            throw new ConflictException("The invoice total exceeds the supported amount.");
        }

        var invoice = new Invoice
        {
            ClientId = request.ClientId,
            ProjectId = request.ProjectId,
            InvoiceNumber = invoiceNumber,
            CurrencyCode = request.CurrencyCode.Trim().ToUpperInvariant(),
            Subtotal = request.Subtotal,
            TaxAmount = request.TaxAmount,
            TotalAmount = totalAmount,
            DueDate = request.DueDate,
            Status = InvoiceStatus.Draft
        };
        database.Invoices.Add(invoice);
        AddAuditRecord(actorId, "invoice.created", "invoice", invoice.Id);
        await database.SaveChangesAsync(cancellationToken);
        return await GetInvoiceAsync(invoice.Id, cancellationToken);
    }

    public async Task<InvoiceDto> UpdateInvoiceStatusAsync(
        Guid id,
        InvoiceStatusUpdateDto request,
        Guid actorId,
        CancellationToken cancellationToken)
    {
        var invoice = await database.Invoices.SingleOrDefaultAsync(
            item => item.Id == id,
            cancellationToken);
        if (invoice is null)
        {
            throw new ResourceNotFoundException("Invoice", id);
        }

        if (!CanTransitionInvoice(invoice.Status, request.Status))
        {
            throw new ConflictException($"An invoice cannot transition from {invoice.Status} to {request.Status}.");
        }

        if (invoice.Status != request.Status)
        {
            var now = DateTimeOffset.UtcNow;
            invoice.Status = request.Status;
            if (request.Status is InvoiceStatus.Sent or InvoiceStatus.Overdue or InvoiceStatus.Paid)
            {
                invoice.IssuedAt ??= now;
            }

            invoice.PaidAt = request.Status == InvoiceStatus.Paid
                ? invoice.PaidAt ?? now
                : null;
            AddAuditRecord(actorId, "invoice.status_changed", "invoice", invoice.Id);
            await database.SaveChangesAsync(cancellationToken);
        }

        return await GetInvoiceAsync(id, cancellationToken);
    }

    public Task<PageResult<NotificationDto>> GetNotificationsAsync(
        Guid userId,
        PageRequest page,
        CancellationToken cancellationToken) =>
        ToPageAsync(
            database.Notifications.AsNoTracking()
                .Where(notification => notification.UserId == userId)
                .OrderByDescending(notification => notification.CreatedAt)
                .Select(notification => new NotificationDto(
                    notification.Id,
                    notification.NotificationType,
                    notification.Title,
                    notification.Body,
                    notification.ActionUrl,
                    notification.ReadAt,
                    notification.CreatedAt)),
            page,
            cancellationToken);

    public async Task MarkNotificationReadAsync(
        Guid userId,
        Guid notificationId,
        CancellationToken cancellationToken)
    {
        var notification = await database.Notifications.SingleOrDefaultAsync(
            item => item.Id == notificationId && item.UserId == userId,
            cancellationToken);
        if (notification is null)
        {
            throw new ResourceNotFoundException("Notification", notificationId);
        }

        if (notification.ReadAt is null)
        {
            notification.ReadAt = DateTimeOffset.UtcNow;
            AddAuditRecord(userId, "notification.read", "notification", notification.Id);
            await database.SaveChangesAsync(cancellationToken);
        }
    }

    public Task<PageResult<AuditLogDto>> GetAuditLogsAsync(PageRequest page, CancellationToken cancellationToken) =>
        ToPageAsync(
            database.AuditLogs.AsNoTracking()
                .OrderByDescending(log => log.OccurredAt)
                .Select(log => new AuditLogDto(
                    log.Id,
                    log.ActorUserId,
                    log.ActorUser == null ? null : log.ActorUser.DisplayName,
                    log.Action,
                    log.EntityType,
                    log.EntityId,
                    log.OccurredAt,
                    log.RequestId,
                    log.SourceIp == null ? null : log.SourceIp.ToString(),
                    log.UserAgent)),
            page,
            cancellationToken);

    private static async Task<PageResult<TDto>> ToPageAsync<TDto>(
        IQueryable<TDto> query,
        PageRequest page,
        CancellationToken cancellationToken)
    {
        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((page.NormalizedPage - 1) * page.NormalizedPageSize)
            .Take(page.NormalizedPageSize)
            .ToListAsync(cancellationToken);
        return new PageResult<TDto>(items, page.NormalizedPage, page.NormalizedPageSize, totalCount);
    }

    private static IQueryable<ProjectDto> ProjectProjection(IQueryable<Project> projects) =>
        projects.Select(project => new ProjectDto(
            project.Id,
            project.ClientId,
            project.Client == null ? null : project.Client.Name,
            project.OwnerUserId,
            project.OwnerUser.DisplayName,
            project.ProjectCode,
            project.Name,
            project.Description,
            project.Status,
            project.StartDate,
            project.TargetEndDate,
            project.CreatedAt));

    private static IQueryable<TaskItemDto> TaskProjection(IQueryable<TaskItem> tasks) =>
        tasks.Select(task => new TaskItemDto(
            task.Id,
            task.ProjectId,
            task.Project.Name,
            task.SprintId,
            task.Sprint == null ? null : task.Sprint.Name,
            task.AssigneeUserId,
            task.AssigneeUser == null ? null : task.AssigneeUser.DisplayName,
            task.CreatedByUserId,
            task.Title,
            task.Description,
            task.Status,
            task.Priority,
            task.DueAt,
            task.CompletedAt,
            task.CreatedAt));

    private static IQueryable<TicketDto> TicketProjection(IQueryable<Ticket> tickets) =>
        tickets.Select(ticket => new TicketDto(
            ticket.Id,
            ticket.TicketNumber,
            ticket.ProjectId,
            ticket.Project.Name,
            ticket.ClientId,
            ticket.Client == null ? null : ticket.Client.Name,
            ticket.Subject,
            ticket.Description,
            ticket.Status,
            ticket.Priority,
            ticket.AssigneeUserId,
            ticket.AssigneeUser == null ? null : ticket.AssigneeUser.DisplayName,
            ticket.CreatedAt));

    private static NotificationDto ToNotificationDto(Notification notification) =>
        new(
            notification.Id,
            notification.NotificationType,
            notification.Title,
            notification.Body,
            notification.ActionUrl,
            notification.ReadAt,
            notification.CreatedAt);

    public async Task<InvoiceDto> GetInvoiceAsync(Guid id, CancellationToken cancellationToken) =>
        await database.Invoices.AsNoTracking()
            .Where(invoice => invoice.Id == id)
            .Select(invoice => new InvoiceDto(
                invoice.Id,
                invoice.ClientId,
                invoice.Client.Name,
                invoice.ProjectId,
                invoice.Project == null ? null : invoice.Project.Name,
                invoice.InvoiceNumber,
                invoice.Status,
                invoice.CurrencyCode,
                invoice.Subtotal,
                invoice.TaxAmount,
                invoice.TotalAmount,
                invoice.IssuedAt,
                invoice.DueDate,
                invoice.PaidAt))
            .SingleOrDefaultAsync(cancellationToken)
        ?? throw new ResourceNotFoundException("Invoice", id);

    private static bool CanTransitionInvoice(InvoiceStatus current, InvoiceStatus next) =>
        current == next ||
        current switch
        {
            InvoiceStatus.Draft => next is InvoiceStatus.Sent or InvoiceStatus.Void,
            InvoiceStatus.Sent => next is InvoiceStatus.Paid or InvoiceStatus.Overdue or InvoiceStatus.Void,
            InvoiceStatus.Overdue => next is InvoiceStatus.Paid or InvoiceStatus.Void,
            _ => false
        };

    private void AddAuditRecord(Guid actorId, string action, string entityType, Guid entityId) =>
        database.AuditLogs.Add(new AuditLog
        {
            ActorUserId = actorId,
            Action = action,
            EntityType = entityType,
            EntityId = entityId
        });
}
