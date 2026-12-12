using StackVeil.Domain.Enums;

namespace StackVeil.Application.DTOs;

public sealed record ClientDto(
    Guid Id,
    string Name,
    string? CompanyName,
    string? PrimaryContactName,
    string? PrimaryContactEmail,
    string? Phone,
    ClientStatus Status,
    DateTimeOffset CreatedAt);

public sealed record ClientWriteDto(
    string Name,
    string? CompanyName,
    string? PrimaryContactName,
    string? PrimaryContactEmail,
    string? Phone,
    ClientStatus Status,
    string? Notes);

public sealed record ProjectDto(
    Guid Id,
    Guid? ClientId,
    string? ClientName,
    Guid OwnerUserId,
    string OwnerName,
    string ProjectCode,
    string Name,
    string? Description,
    ProjectStatus Status,
    DateOnly? StartDate,
    DateOnly? TargetEndDate,
    DateTimeOffset CreatedAt);

public sealed record ProjectWriteDto(
    Guid? ClientId,
    Guid OwnerUserId,
    string ProjectCode,
    string Name,
    string? Description,
    ProjectStatus Status,
    DateOnly? StartDate,
    DateOnly? TargetEndDate);

public sealed record TeamMemberDto(
    Guid Id,
    Guid ProjectId,
    string ProjectName,
    Guid UserId,
    string UserName,
    string MemberRole,
    DateTimeOffset JoinedAt);

public sealed record SprintDto(
    Guid Id,
    Guid ProjectId,
    string ProjectName,
    string Name,
    string? Goal,
    SprintStatus Status,
    DateOnly StartDate,
    DateOnly EndDate);

public sealed record TaskItemDto(
    Guid Id,
    Guid ProjectId,
    string ProjectName,
    Guid? SprintId,
    string? SprintName,
    Guid? AssigneeUserId,
    string? AssigneeName,
    Guid CreatedByUserId,
    string Title,
    string? Description,
    TaskItemStatus Status,
    TaskPriority Priority,
    DateTimeOffset? DueAt,
    DateTimeOffset? CompletedAt,
    DateTimeOffset CreatedAt);

public sealed record TaskItemWriteDto(
    Guid ProjectId,
    Guid? SprintId,
    Guid? AssigneeUserId,
    string Title,
    string? Description,
    TaskItemStatus Status,
    TaskPriority Priority,
    DateTimeOffset? DueAt);

public sealed record TaskItemStatusUpdateDto(TaskItemStatus Status);

public sealed record TicketDto(
    Guid Id,
    long TicketNumber,
    Guid ProjectId,
    string ProjectName,
    Guid? ClientId,
    string? ClientName,
    string Subject,
    string Description,
    TicketStatus Status,
    TaskPriority Priority,
    Guid? AssigneeUserId,
    string? AssigneeName,
    DateTimeOffset CreatedAt);

public sealed record TicketWriteDto(
    Guid ProjectId,
    Guid? ClientId,
    string Subject,
    string Description,
    TaskPriority Priority);

public sealed record TicketStatusUpdateDto(TicketStatus Status);

public sealed record InvoiceDto(
    Guid Id,
    Guid ClientId,
    string ClientName,
    Guid? ProjectId,
    string? ProjectName,
    string InvoiceNumber,
    InvoiceStatus Status,
    string CurrencyCode,
    decimal Subtotal,
    decimal TaxAmount,
    decimal TotalAmount,
    DateTimeOffset? IssuedAt,
    DateOnly? DueDate,
    DateTimeOffset? PaidAt);

public sealed record NotificationDto(
    Guid Id,
    string NotificationType,
    string Title,
    string Body,
    string? ActionUrl,
    DateTimeOffset? ReadAt,
    DateTimeOffset CreatedAt);

public sealed record AuditLogDto(
    Guid Id,
    Guid? ActorUserId,
    string? ActorName,
    string Action,
    string EntityType,
    Guid? EntityId,
    DateTimeOffset OccurredAt,
    Guid? RequestId,
    string? SourceIp,
    string? UserAgent);
