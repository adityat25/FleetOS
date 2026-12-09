namespace FleetOS.Domain.Entities.Billings;

public sealed class InvoiceAdjustment
{
    public Guid Id { get; init; }
    public Guid InvoiceId { get; init; }
    public string Kind { get; init; } = null!;
    public decimal Amount { get; init; }
    public string Reason { get; init; } = null!;
    public string EvidenceReference { get; init; } = null!;
    public string RequestedBy { get; init; } = null!;
    public DateTime RequestedAt { get; init; }
    public decimal BeforeTotal { get; init; }
    public decimal BeforeAllocated { get; init; }
    public DateTime? InvoiceRevision { get; init; }
    public string State { get; private set; } = "Pending";
    public Guid Revision { get; private set; } = Guid.NewGuid();
    public string? ReviewedBy { get; private set; }
    public DateTime? ReviewedAt { get; private set; }
    public string? ReviewNote { get; private set; }
    public string? PostedBy { get; private set; }
    public DateTime? PostedAt { get; private set; }
    public DateOnly? EffectiveDate { get; private set; }
    public decimal? AfterTotal { get; private set; }

    public void Review(bool approve, string actor, string? note)
    {
        State = approve ? "Approved" : "Rejected";
        ReviewedBy = actor;
        ReviewedAt = DateTime.UtcNow;
        ReviewNote = note;
        Revision = Guid.NewGuid();
    }

    public void Invalidate()
    {
        State = "Stale";
        Revision = Guid.NewGuid();
    }

    public void Post(string actor, DateOnly effectiveDate, decimal afterTotal)
    {
        State = "Posted";
        PostedBy = actor;
        PostedAt = DateTime.UtcNow;
        EffectiveDate = effectiveDate;
        AfterTotal = afterTotal;
        Revision = Guid.NewGuid();
    }
}
