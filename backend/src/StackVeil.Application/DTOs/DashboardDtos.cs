namespace StackVeil.Application.DTOs;

public sealed record DashboardSummaryDto(
    int ActiveProjects,
    int OpenTasks,
    int UnresolvedTickets,
    int OutstandingInvoices,
    IReadOnlyList<CurrencyAmountDto> OutstandingByCurrency,
    IReadOnlyList<CurrencyAmountDto> PaidByCurrency);

public sealed record CurrencyAmountDto(string CurrencyCode, decimal Amount);

public sealed record PageRequest(int Page = 1, int PageSize = 25)
{
    public int NormalizedPage => Math.Max(1, Page);
    public int NormalizedPageSize => Math.Clamp(PageSize, 1, 100);
}

public sealed record PageResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);
