using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StackVeil.Application.Abstractions;
using StackVeil.Application.DTOs;
using StackVeil.Domain.Common;

namespace StackVeil.API.Controllers;

[ApiController]
[Route("api")]
[Authorize]
public sealed class WorkspaceController(IWorkspaceService workspaceService) : ControllerBase
{
    [HttpGet("clients")]
    [Authorize(Policy = PermissionKeys.ClientsRead)]
    public async Task<IActionResult> Clients([FromQuery] int page = 1, [FromQuery] int pageSize = 25) =>
        Ok(await workspaceService.GetClientsAsync(new PageRequest(page, pageSize), HttpContext.RequestAborted));

    [HttpGet("clients/{id:guid}")]
    [Authorize(Policy = PermissionKeys.ClientsRead)]
    public async Task<IActionResult> Client(Guid id, CancellationToken cancellationToken) =>
        Ok(await workspaceService.GetClientAsync(id, cancellationToken));

    [HttpPost("clients")]
    [Authorize(Policy = PermissionKeys.ClientsManage)]
    public async Task<IActionResult> CreateClient(ClientWriteDto request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var client = await workspaceService.CreateClientAsync(request, userId, cancellationToken);
        return CreatedAtAction(nameof(Client), new { id = client.Id }, client);
    }

    [HttpGet("projects")]
    [Authorize(Policy = PermissionKeys.ProjectsRead)]
    public async Task<IActionResult> Projects([FromQuery] int page = 1, [FromQuery] int pageSize = 25) =>
        Ok(await workspaceService.GetProjectsAsync(new PageRequest(page, pageSize), HttpContext.RequestAborted));

    [HttpGet("projects/{id:guid}")]
    [Authorize(Policy = PermissionKeys.ProjectsRead)]
    public async Task<IActionResult> Project(Guid id, CancellationToken cancellationToken) =>
        Ok(await workspaceService.GetProjectAsync(id, cancellationToken));

    [HttpPost("projects")]
    [Authorize(Policy = PermissionKeys.ProjectsManage)]
    public async Task<IActionResult> CreateProject(ProjectWriteDto request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var project = await workspaceService.CreateProjectAsync(request, userId, cancellationToken);
        return CreatedAtAction(nameof(Project), new { id = project.Id }, project);
    }

    [HttpGet("team-members")]
    [Authorize(Policy = PermissionKeys.UsersRead)]
    public async Task<IActionResult> TeamMembers([FromQuery] int page = 1, [FromQuery] int pageSize = 25) =>
        Ok(await workspaceService.GetTeamMembersAsync(new PageRequest(page, pageSize), HttpContext.RequestAborted));

    [HttpGet("sprints")]
    [Authorize(Policy = PermissionKeys.TasksRead)]
    public async Task<IActionResult> Sprints([FromQuery] int page = 1, [FromQuery] int pageSize = 25) =>
        Ok(await workspaceService.GetSprintsAsync(new PageRequest(page, pageSize), HttpContext.RequestAborted));

    [HttpGet("tasks")]
    [Authorize(Policy = PermissionKeys.TasksRead)]
    public async Task<IActionResult> Tasks([FromQuery] int page = 1, [FromQuery] int pageSize = 25) =>
        Ok(await workspaceService.GetTasksAsync(new PageRequest(page, pageSize), HttpContext.RequestAborted));

    [HttpGet("tasks/{id:guid}")]
    [Authorize(Policy = PermissionKeys.TasksRead)]
    public async Task<IActionResult> Task(Guid id, CancellationToken cancellationToken) =>
        Ok(await workspaceService.GetTaskAsync(id, cancellationToken));

    [HttpPost("tasks")]
    [Authorize(Policy = PermissionKeys.TasksManage)]
    public async Task<IActionResult> CreateTask(TaskItemWriteDto request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var task = await workspaceService.CreateTaskAsync(request, userId, cancellationToken);
        return CreatedAtAction(nameof(Task), new { id = task.Id }, task);
    }

    [HttpPatch("tasks/{id:guid}/status")]
    [Authorize(Policy = PermissionKeys.TasksManage)]
    public async Task<IActionResult> UpdateTaskStatus(
        Guid id,
        TaskItemStatusUpdateDto request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        return Ok(await workspaceService.UpdateTaskStatusAsync(id, request, userId, cancellationToken));
    }

    [HttpGet("tickets")]
    [Authorize(Policy = PermissionKeys.TicketsRead)]
    public async Task<IActionResult> Tickets([FromQuery] int page = 1, [FromQuery] int pageSize = 25) =>
        Ok(await workspaceService.GetTicketsAsync(new PageRequest(page, pageSize), HttpContext.RequestAborted));

    [HttpGet("tickets/{id:guid}")]
    [Authorize(Policy = PermissionKeys.TicketsRead)]
    public async Task<IActionResult> Ticket(Guid id, CancellationToken cancellationToken) =>
        Ok(await workspaceService.GetTicketAsync(id, cancellationToken));

    [HttpPost("tickets")]
    [Authorize(Policy = PermissionKeys.TicketsManage)]
    public async Task<IActionResult> CreateTicket(TicketWriteDto request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var ticket = await workspaceService.CreateTicketAsync(request, userId, cancellationToken);
        return CreatedAtAction(nameof(Ticket), new { id = ticket.Id }, ticket);
    }

    [HttpPatch("tickets/{id:guid}/status")]
    [Authorize(Policy = PermissionKeys.TicketsManage)]
    public async Task<IActionResult> UpdateTicketStatus(
        Guid id,
        TicketStatusUpdateDto request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        return Ok(await workspaceService.UpdateTicketStatusAsync(id, request, userId, cancellationToken));
    }

    [HttpGet("invoices")]
    [Authorize(Policy = PermissionKeys.InvoicesRead)]
    public async Task<IActionResult> Invoices([FromQuery] int page = 1, [FromQuery] int pageSize = 25) =>
        Ok(await workspaceService.GetInvoicesAsync(new PageRequest(page, pageSize), HttpContext.RequestAborted));

    [HttpGet("invoices/{id:guid}")]
    [Authorize(Policy = PermissionKeys.InvoicesRead)]
    public async Task<IActionResult> Invoice(Guid id, CancellationToken cancellationToken) =>
        Ok(await workspaceService.GetInvoiceAsync(id, cancellationToken));

    [HttpPost("invoices")]
    [Authorize(Policy = PermissionKeys.InvoicesManage)]
    public async Task<IActionResult> CreateInvoice(InvoiceWriteDto request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var invoice = await workspaceService.CreateInvoiceAsync(request, userId, cancellationToken);
        return CreatedAtAction(nameof(Invoice), new { id = invoice.Id }, invoice);
    }

    [HttpPatch("invoices/{id:guid}/status")]
    [Authorize(Policy = PermissionKeys.InvoicesManage)]
    public async Task<IActionResult> UpdateInvoiceStatus(
        Guid id,
        InvoiceStatusUpdateDto request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        return Ok(await workspaceService.UpdateInvoiceStatusAsync(id, request, userId, cancellationToken));
    }

    [HttpGet("notifications")]
    public async Task<IActionResult> Notifications([FromQuery] int page = 1, [FromQuery] int pageSize = 25)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        return Ok(await workspaceService.GetNotificationsAsync(
            userId, new PageRequest(page, pageSize), HttpContext.RequestAborted));
    }

    [HttpPatch("notifications/{id:guid}/read")]
    public async Task<IActionResult> MarkNotificationRead(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        await workspaceService.MarkNotificationReadAsync(userId, id, cancellationToken);
        return NoContent();
    }

    [HttpGet("audit-logs")]
    [Authorize(Policy = PermissionKeys.AuditRead)]
    public async Task<IActionResult> AuditLogs([FromQuery] int page = 1, [FromQuery] int pageSize = 25) =>
        Ok(await workspaceService.GetAuditLogsAsync(new PageRequest(page, pageSize), HttpContext.RequestAborted));

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);
}
