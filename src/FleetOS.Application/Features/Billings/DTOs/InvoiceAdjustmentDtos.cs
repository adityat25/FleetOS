using System.ComponentModel.DataAnnotations;
using FleetOS.Application.Common.Pagination;

namespace FleetOS.Application.Features.Billings.DTOs;

public sealed class InvoiceAdjustmentInput
{
    public Guid Id { get; init; }
    public Guid InvoiceId { get; init; }
    [Required, RegularExpression("^(Charge|Deduction)$")] public string Kind { get; init; } = "";
    [Range(typeof(decimal), "0.01", "999999999999")] public decimal Amount { get; init; }
    [Required, StringLength(600)] public string Reason { get; init; } = "";
    [Required, StringLength(350)] public string EvidenceReference { get; init; } = "";
}

public sealed record ReviewInvoiceAdjustment(Guid Revision, bool Approve, [StringLength(600)] string? Note);
public sealed record PostInvoiceAdjustment(Guid Revision, DateOnly EffectiveDate);
public sealed record InvoiceAdjustmentDto(Guid Id, Guid InvoiceId, string InvoiceNumber, string Kind, decimal Amount,
    string State, Guid Revision, string Reason, string EvidenceReference, string RequestedBy, DateTime RequestedAt,
    string? ReviewedBy, DateTime? ReviewedAt, string? ReviewNote, string? PostedBy, DateTime? PostedAt,
    DateOnly? EffectiveDate, decimal BeforeTotal, decimal? AfterTotal);

public sealed class InvoiceAdjustmentQuery : PagedRequest
{
    [RegularExpression("^(Pending|Approved|Posted|Rejected|Stale)$")] public string? State { get; init; }
    public Guid? InvoiceId { get; init; }
}

public sealed record CopilotAdjustmentStatus(string? State, int TotalRecords, IReadOnlyList<InvoiceAdjustmentDto> Requests);

public sealed record TripBillingReconciliation(Guid TripId, Guid? InvoiceId, string? InvoiceNumber,
    decimal? BookedFreight, decimal? InvoiceFreight, decimal? TaxAmount, decimal? BilledAmount, decimal? BilledMinusBooked,
    decimal PostedCharges, decimal PostedDeductions, decimal PendingDeductions,
    decimal ApprovedUnpostedDeductions, decimal CreditBalance, string Currency);
