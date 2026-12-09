using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Billings.DTOs;
using FleetOS.Application.Features.Billings.Interfaces;
using FleetOS.Infrastructure.Persistence;
using FleetOS.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Services.Billings;

internal sealed class ReceivablesService(FleetDbContext db, FleetCalendar calendar) : IReceivablesService
{
    public async Task<ReceivablesTotals> SummaryAsync(CancellationToken ct)
    {
        var totals = await Group(ReceivableBalances.Open(db, calendar.Today))
            .GroupBy(_ => 1).Select(group => new
            {
                Outstanding = group.Sum(x => x.Outstanding),
                Overdue = group.Sum(x => x.Overdue),
                Customers = group.Count()
            }).SingleOrDefaultAsync(ct);
        return new(totals?.Outstanding ?? 0, totals?.Overdue ?? 0, totals?.Customers ?? 0, "INR");
    }

    public async Task<PagedResult<ReceivableCustomer>> CustomersAsync(ReceivablesQuery request, CancellationToken ct)
    {
        var rows = ReceivableBalances.Open(db, calendar.Today);
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim();
            rows = rows.Where(x => x.CustomerName.Contains(search));
        }
        var totals = Group(rows);
        if (request.OverdueOnly)
            totals = totals.Where(row => row.Overdue > 0);
        var page = await totals.OrderByDescending(x => x.Overdue).ThenByDescending(x => x.Outstanding)
            .ThenBy(x => x.CustomerId).ToPageAsync(request, ct);
        return MapPage(page, x => new ReceivableCustomer(x.CustomerId, x.CustomerName, x.Outstanding, x.Overdue,
            x.InvoiceCount, x.OldestOverdueDate));
    }

    public async Task<PagedResult<ReceivableInvoice>> InvoicesAsync(Guid customerId, PagedRequest request, CancellationToken ct)
    {
        var page = await ReceivableBalances.Open(db, calendar.Today).Where(x => x.CustomerId == customerId)
            .OrderBy(x => x.DueDate).ThenBy(x => x.InvoiceId).ToPageAsync(request, ct);
        return MapPage(page, x => new ReceivableInvoice(x.InvoiceId, x.CustomerId, x.CustomerName, x.InvoiceNumber,
            x.DueDate, x.OriginalAmount, x.AllocatedPayments, x.Outstanding, x.IsOverdue));
    }

    private static PagedResult<TResult> MapPage<T, TResult>(PagedResult<T> page, Func<T, TResult> map) => new()
    {
        Items = page.Items.Select(map).ToArray(),
        PageNumber = page.PageNumber,
        PageSize = page.PageSize,
        TotalRecords = page.TotalRecords
    };

    private static IQueryable<CustomerBalance> Group(IQueryable<ReceivableBalances.Balance> rows) =>
        rows.GroupBy(x => new { x.CustomerId, x.CustomerName }).Select(group => new CustomerBalance
        {
            CustomerId = group.Key.CustomerId,
            CustomerName = group.Key.CustomerName,
            Outstanding = group.Sum(x => x.Outstanding),
            Overdue = group.Sum(x => x.IsOverdue ? x.Outstanding : 0),
            InvoiceCount = group.Count(),
            OldestOverdueDate = group.Min(x => x.IsOverdue ? x.DueDate : (DateOnly?)null)
        });

    private sealed class CustomerBalance
    {
        public Guid CustomerId { get; init; }
        public string CustomerName { get; init; } = "";
        public decimal Outstanding { get; init; }
        public decimal Overdue { get; init; }
        public int InvoiceCount { get; init; }
        public DateOnly? OldestOverdueDate { get; init; }
    }
}
