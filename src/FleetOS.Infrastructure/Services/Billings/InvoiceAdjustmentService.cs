using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Billings.DTOs;
using FleetOS.Application.Features.Billings.Interfaces;
using FleetOS.Application.Models;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Billings;
using FleetOS.Domain.Enums;
using FleetOS.Infrastructure.Persistence;
using FleetOS.Infrastructure.Repositories;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Services.Billings;

internal sealed class InvoiceAdjustmentService(FleetDbContext db, IInvoiceRepository invoices, FleetCalendar calendar)
    : IInvoiceAdjustmentService
{
    public async Task<Result<Guid>> RequestAsync(InvoiceAdjustmentInput input, string actor, CancellationToken ct)
    {
        if (input.Id == Guid.Empty || input.Kind is not ("Charge" or "Deduction") || input.Amount <= 0 ||
            Math.Round(input.Amount, 2) != input.Amount || string.IsNullOrWhiteSpace(input.Reason) ||
            string.IsNullOrWhiteSpace(input.EvidenceReference))
            return Result<Guid>.Failure("Enter an adjustment, positive amount, reason, and evidence reference.");

        var previous = await db.InvoiceAdjustments.AsNoTracking().SingleOrDefaultAsync(x => x.Id == input.Id, ct);
        if (previous is not null)
            return ExistingRequest(previous, input, actor);

        var invoice = await invoices.GetWithAllocationsAsync(input.InvoiceId, ct);
        if (invoice?.IssuedAt is null || invoice.Status == InvoiceStatusEnum.Cancelled)
            return Result<Guid>.Failure("Only active issued invoices can receive an adjustment.");
        if (input.Kind == "Deduction" && input.Amount > invoice.TotalAmount)
            return Result<Guid>.Failure("A deduction cannot exceed the invoice total.");

        db.InvoiceAdjustments.Add(new InvoiceAdjustment
        {
            Id = input.Id, InvoiceId = invoice.Id, Kind = input.Kind, Amount = input.Amount,
            Reason = input.Reason.Trim(), EvidenceReference = input.EvidenceReference.Trim(),
            RequestedBy = actor, RequestedAt = DateTime.UtcNow, BeforeTotal = invoice.TotalAmount,
            BeforeAllocated = invoice.PaidAmount, InvoiceRevision = invoice.UpdatedAt
        });
        try
        {
            await db.SaveChangesAsync(ct);
            return Result<Guid>.Ok(input.Id, "Adjustment submitted for review.");
        }
        catch (DbUpdateException error) when (error.InnerException is SqlException { Number: 2601 or 2627 })
        {
            var existing = await db.InvoiceAdjustments.AsNoTracking().SingleAsync(x => x.Id == input.Id, ct);
            return ExistingRequest(existing, input, actor);
        }
    }

    public async Task<Result> ReviewAsync(Guid id, ReviewInvoiceAdjustment input, string actor, CancellationToken ct)
    {
        var adjustment = await db.InvoiceAdjustments.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (adjustment is null || adjustment.State != "Pending" || adjustment.Revision != input.Revision)
            return Result.Failure("This adjustment changed. Reload the queue.");
        if (adjustment.RequestedBy == actor)
            return Result.Failure("An independent reviewer must review this adjustment.");
        if (!input.Approve && string.IsNullOrWhiteSpace(input.Note))
            return Result.Failure("Enter a reason for rejecting the adjustment.");

        var invoice = await invoices.GetWithAllocationsAsync(adjustment.InvoiceId, ct);
        if (input.Approve && !MatchesInvoice(adjustment, invoice))
            return await InvalidateAsync(adjustment, ct);

        adjustment.Review(input.Approve, actor, input.Note?.Trim());
        return await SaveAsync(input.Approve ? "Adjustment approved." : "Adjustment rejected.", ct);
    }

    public async Task<Result> PostAsync(Guid id, PostInvoiceAdjustment input, string actor, CancellationToken ct)
    {
        var adjustment = await db.InvoiceAdjustments.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (adjustment is null || adjustment.RequestedBy == actor)
            return Result.Failure("An independent approver must post this adjustment.");
        if (adjustment.State == "Posted")
            return Result.Ok("Adjustment already posted.");
        if (adjustment.State != "Approved" || adjustment.Revision != input.Revision)
            return Result.Failure("Review the current approved adjustment before posting.");
        if (input.EffectiveDate < new DateOnly(1990, 1, 1) || input.EffectiveDate > calendar.Today)
            return Result.Failure("Enter an effective date on or before today.");

        var invoice = await invoices.GetWithAllocationsAsync(adjustment.InvoiceId, ct);
        if (!MatchesInvoice(adjustment, invoice))
            return await InvalidateAsync(adjustment, ct);

        var delta = adjustment.Kind == "Charge" ? adjustment.Amount : -adjustment.Amount;
        if (invoice!.TotalAmount + delta < 0)
            return Result.Failure("A deduction cannot make the invoice total negative.");

        invoice.PostAdjustment(delta, actor);
        adjustment.Post(actor, input.EffectiveDate, invoice.TotalAmount);
        return await SaveAsync("Adjustment posted.", ct);
    }

    public async Task<PagedResult<InvoiceAdjustmentDto>> ListAsync(InvoiceAdjustmentQuery input, CancellationToken ct)
    {
        var adjustments = db.InvoiceAdjustments.AsNoTracking();
        if (input.InvoiceId.HasValue)
            adjustments = adjustments.Where(x => x.InvoiceId == input.InvoiceId);
        if (input.State is not null)
            adjustments = adjustments.Where(x => x.State == input.State);

        var query = from row in adjustments
                    join invoice in db.Invoices.AsNoTracking() on row.InvoiceId equals invoice.Id
                    select new { Row = row, invoice.InvoiceNumber };
        var page = await query.OrderBy(x => x.Row.State != "Pending").ThenBy(x => x.Row.State != "Approved")
            .ThenByDescending(x => x.Row.RequestedAt).ThenBy(x => x.Row.Id).ToPageAsync(input, ct);
        return new()
        {
            Items = page.Items.Select(x => ToDto(x.Row, x.InvoiceNumber)).ToArray(),
            PageNumber = page.PageNumber,
            PageSize = page.PageSize,
            TotalRecords = page.TotalRecords
        };
    }

    public Task<List<Guid>> ResolveTripAsync(string reference, CancellationToken ct) =>
        db.Trips.AsNoTracking().Where(trip => trip.TripNumber == reference ||
                (trip.Invoice != null && trip.Invoice.InvoiceNumber == reference))
            .OrderBy(trip => trip.Id).Select(trip => trip.Id).Take(2).ToListAsync(ct);

    public async Task<TripBillingReconciliation?> ReconcileAsync(Guid tripId, CancellationToken ct)
    {
        if (!await db.Trips.AnyAsync(x => x.Id == tripId, ct))
            return null;
        var booked = await db.TripPricingSnapshots.AsNoTracking().Where(x => x.TripId == tripId)
            .Select(x => (decimal?)x.BookedFreight).SingleOrDefaultAsync(ct);
        var invoice = await db.Invoices.AsNoTracking().Where(x => x.TripId == tripId && x.IssuedAt.HasValue &&
            x.Status != InvoiceStatusEnum.Cancelled).Include(x => x.PaymentAllocations).SingleOrDefaultAsync(ct);
        if (invoice is null)
            return new(tripId, null, null, booked, null, null, null, null, 0, 0, 0, 0, 0, "INR");

        var amounts = await db.InvoiceAdjustments.AsNoTracking().Where(x => x.InvoiceId == invoice.Id)
            .GroupBy(row => new { row.State, row.Kind })
            .Select(group => new { group.Key.State, group.Key.Kind, Amount = group.Sum(row => row.Amount) }).ToListAsync(ct);
        decimal Amount(string state, string kind) =>
            amounts.SingleOrDefault(x => x.State == state && x.Kind == kind)?.Amount ?? 0;
        return new(tripId, invoice.Id, invoice.InvoiceNumber, booked, invoice.FreightAmount, invoice.GSTAmount, invoice.TotalAmount,
            invoice.TotalAmount - booked, Amount("Posted", "Charge"), Amount("Posted", "Deduction"),
            Amount("Pending", "Deduction"), Amount("Approved", "Deduction"), invoice.CreditBalance, "INR");
    }

    private static bool MatchesInvoice(InvoiceAdjustment adjustment, Invoice? invoice) =>
        invoice?.IssuedAt is not null && invoice.Status != InvoiceStatusEnum.Cancelled &&
        invoice.TotalAmount == adjustment.BeforeTotal && invoice.PaidAmount == adjustment.BeforeAllocated &&
        invoice.UpdatedAt == adjustment.InvoiceRevision;

    private async Task<Result> InvalidateAsync(InvoiceAdjustment adjustment, CancellationToken ct)
    {
        adjustment.Invalidate();
        var saved = await SaveAsync("", ct);
        return saved.Success
            ? Result.Failure("The invoice or its payment allocations changed. Submit a new request for the updated amount.")
            : saved;
    }

    private async Task<Result> SaveAsync(string message, CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            return Result.Ok(message);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result.Failure("The invoice or adjustment changed. Reload and try again.");
        }
    }

    private static Result<Guid> ExistingRequest(InvoiceAdjustment previous, InvoiceAdjustmentInput input, string actor) =>
        previous.InvoiceId == input.InvoiceId && previous.RequestedBy == actor && previous.Kind == input.Kind &&
        previous.Amount == input.Amount && previous.Reason == input.Reason.Trim() &&
        previous.EvidenceReference == input.EvidenceReference.Trim()
            ? Result<Guid>.Ok(previous.Id)
            : Result<Guid>.Failure("That request ID is already used by another adjustment.");

    private static InvoiceAdjustmentDto ToDto(InvoiceAdjustment row, string invoiceNumber) =>
        new(row.Id, row.InvoiceId, invoiceNumber, row.Kind, row.Amount, row.State, row.Revision, row.Reason,
            row.EvidenceReference, row.RequestedBy, DateTime.SpecifyKind(row.RequestedAt, DateTimeKind.Utc),
            row.ReviewedBy, Utc(row.ReviewedAt), row.ReviewNote, row.PostedBy, Utc(row.PostedAt),
            row.EffectiveDate, row.BeforeTotal, row.AfterTotal);

    private static DateTime? Utc(DateTime? date) => date is { } value
        ? DateTime.SpecifyKind(value, DateTimeKind.Utc) : null;
}
