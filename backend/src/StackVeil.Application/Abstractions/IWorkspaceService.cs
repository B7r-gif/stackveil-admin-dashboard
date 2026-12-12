using StackVeil.Application.DTOs;

namespace StackVeil.Application.Abstractions;

public interface IWorkspaceService
{
    Task<PageResult<ClientDto>> GetClientsAsync(PageRequest page, CancellationToken cancellationToken);
    Task<ClientDto> GetClientAsync(Guid id, CancellationToken cancellationToken);
    Task<ClientDto> CreateClientAsync(ClientWriteDto request, Guid actorId, CancellationToken cancellationToken);
    Task<PageResult<ProjectDto>> GetProjectsAsync(PageRequest page, CancellationToken cancellationToken);
    Task<ProjectDto> GetProjectAsync(Guid id, CancellationToken cancellationToken);
    Task<ProjectDto> CreateProjectAsync(ProjectWriteDto request, Guid actorId, CancellationToken cancellationToken);
    Task<PageResult<TeamMemberDto>> GetTeamMembersAsync(PageRequest page, CancellationToken cancellationToken);
    Task<PageResult<SprintDto>> GetSprintsAsync(PageRequest page, CancellationToken cancellationToken);
    Task<PageResult<TaskItemDto>> GetTasksAsync(PageRequest page, CancellationToken cancellationToken);
    Task<TaskItemDto> GetTaskAsync(Guid id, CancellationToken cancellationToken);
    Task<TaskItemDto> CreateTaskAsync(TaskItemWriteDto request, Guid actorId, CancellationToken cancellationToken);
    Task<TaskItemDto> UpdateTaskStatusAsync(
        Guid id,
        TaskItemStatusUpdateDto request,
        Guid actorId,
        CancellationToken cancellationToken);
    Task<PageResult<TicketDto>> GetTicketsAsync(PageRequest page, CancellationToken cancellationToken);
    Task<TicketDto> GetTicketAsync(Guid id, CancellationToken cancellationToken);
    Task<TicketDto> CreateTicketAsync(TicketWriteDto request, Guid actorId, CancellationToken cancellationToken);
    Task<TicketDto> UpdateTicketStatusAsync(
        Guid id,
        TicketStatusUpdateDto request,
        Guid actorId,
        CancellationToken cancellationToken);
    Task<PageResult<InvoiceDto>> GetInvoicesAsync(PageRequest page, CancellationToken cancellationToken);
    Task<InvoiceDto> GetInvoiceAsync(Guid id, CancellationToken cancellationToken);
    Task<InvoiceDto> CreateInvoiceAsync(
        InvoiceWriteDto request,
        Guid actorId,
        CancellationToken cancellationToken);
    Task<InvoiceDto> UpdateInvoiceStatusAsync(
        Guid id,
        InvoiceStatusUpdateDto request,
        Guid actorId,
        CancellationToken cancellationToken);
    Task<PageResult<NotificationDto>> GetNotificationsAsync(Guid userId, PageRequest page, CancellationToken cancellationToken);
    Task MarkNotificationReadAsync(Guid userId, Guid notificationId, CancellationToken cancellationToken);
    Task<PageResult<AuditLogDto>> GetAuditLogsAsync(PageRequest page, CancellationToken cancellationToken);
}
