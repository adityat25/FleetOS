using FleetOS.Domain.Enums;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Repositories;

internal static class ReceivableBalances
{
    public static IQueryable<Balance> Open(FleetDbContext db, DateOnly today)
    {
        var allocations = (from allocation in db.PaymentAllocations
                           join payment in db.Payments on allocation.PaymentId equals payment.Id
                           group allocation by allocation.InvoiceId into amounts
                           select new { InvoiceId = amounts.Key, Paid = (decimal?)amounts.Sum(row => row.AllocatedAmount) });
        return from invoice in db.Invoices.AsNoTracking()
               where invoice.IssuedAt.HasValue && invoice.Status != InvoiceStatusEnum.Cancelled
               join allocation in allocations on invoice.Id equals allocation.InvoiceId into totals
               from allocation in totals.DefaultIfEmpty()
               let paid = allocation.Paid ?? 0
               let outstanding = invoice.TotalAmount - paid
               where outstanding > 0
               select new Balance
               {
                   InvoiceId = invoice.Id,
                   CustomerId = invoice.CustomerId,
                   CustomerName = invoice.Customer.CustomerName,
                   InvoiceNumber = invoice.InvoiceNumber,
                   DueDate = invoice.DueDate,
                   OriginalAmount = invoice.TotalAmount,
                   AllocatedPayments = paid,
                   Outstanding = outstanding,
                   IsOverdue = invoice.DueDate < today
               };
    }

    internal sealed class Balance
    {
        public Guid InvoiceId { get; init; }
        public Guid CustomerId { get; init; }
        public string CustomerName { get; init; } = "";
        public string InvoiceNumber { get; init; } = "";
        public DateOnly DueDate { get; init; }
        public decimal OriginalAmount { get; init; }
        public decimal AllocatedPayments { get; init; }
        public decimal Outstanding { get; init; }
        public bool IsOverdue { get; init; }
    }
}
