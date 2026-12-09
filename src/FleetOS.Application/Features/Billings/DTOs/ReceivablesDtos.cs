using System.ComponentModel.DataAnnotations;
using FleetOS.Application.Common.Pagination;

namespace FleetOS.Application.Features.Billings.DTOs;

public sealed record ReceivablesTotals(decimal Outstanding, decimal Overdue, int CustomerCount, string Currency);
public sealed record ReceivableCustomer(Guid CustomerId, string CustomerName, decimal Outstanding,
    decimal Overdue, int InvoiceCount, DateOnly? OldestOverdueDate);
public sealed record ReceivableInvoice(Guid InvoiceId, Guid CustomerId, string CustomerName, string InvoiceNumber,
    DateOnly DueDate, decimal OriginalAmount, decimal AllocatedPayments, decimal Outstanding, bool IsOverdue);

public sealed class ReceivablesQuery : PagedRequest
{
    [StringLength(100)] public string? Search { get; init; }
    public bool OverdueOnly { get; init; }
}
