using Microsoft.EntityFrameworkCore;
using StackVeil.Application.Abstractions;
using StackVeil.Application.DTOs;
using StackVeil.Domain.Enums;

namespace StackVeil.Infrastructure.Services;

public sealed class DashboardService(IStackVeilDbContext database) : IDashboardService
{
    public async Task<DashboardSummaryDto> GetSummaryAsync(CancellationToken cancellationToken)
    {
        var activeProjects = await database.Projects.CountAsync(
            project => project.Status == ProjectStatus.Active && project.ArchivedAt == null,
            cancellationToken);
        var openTasks = await database.TaskItems.CountAsync(
            task => task.Status != TaskItemStatus.Done,
            cancellationToken);
        var unresolvedTickets = await database.Tickets.CountAsync(
            ticket => ticket.Status != TicketStatus.Resolved && ticket.Status != TicketStatus.Closed,
            cancellationToken);
        var outstandingInvoices = await database.Invoices.CountAsync(
            invoice => invoice.Status == InvoiceStatus.Sent || invoice.Status == InvoiceStatus.Overdue,
            cancellationToken);
        var outstandingByCurrency = await database.Invoices
            .Where(invoice => invoice.Status == InvoiceStatus.Sent || invoice.Status == InvoiceStatus.Overdue)
            .GroupBy(invoice => invoice.CurrencyCode)
            .Select(group => new CurrencyAmountDto(group.Key, group.Sum(invoice => invoice.TotalAmount)))
            .OrderBy(item => item.CurrencyCode)
            .ToListAsync(cancellationToken);
        var paidByCurrency = await database.Invoices
            .Where(invoice => invoice.Status == InvoiceStatus.Paid)
            .GroupBy(invoice => invoice.CurrencyCode)
            .Select(group => new CurrencyAmountDto(group.Key, group.Sum(invoice => invoice.TotalAmount)))
            .OrderBy(item => item.CurrencyCode)
            .ToListAsync(cancellationToken);

        return new DashboardSummaryDto(
            activeProjects,
            openTasks,
            unresolvedTickets,
            outstandingInvoices,
            outstandingByCurrency,
            paidByCurrency);
    }
}
