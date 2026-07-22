using FleetOS.Domain.Common;
using FleetOS.Domain.Entities.Billings;

namespace FleetOS.Domain.Entities.Billings;

public sealed class PaymentAllocation
    : BaseEntity<Guid>
{
    public Guid PaymentId
    {
        get;
        private set;
    }

    public Guid InvoiceId
    {
        get;
        private set;
    }

    public decimal AllocatedAmount
    {
        get;
        private set;
    }

    public string? Remarks
    {
        get;
        private set;
    }

    public Payment Payment
    {
        get;
        private set;
    } = null!;

    public Invoice Invoice
    {
        get;
        private set;
    } = null!;

    private PaymentAllocation()
    {
    }

    internal PaymentAllocation(
        Guid paymentId,
        Guid invoiceId,
        decimal allocatedAmount,
        string? remarks)
    {
        Id = Guid.NewGuid();

        PaymentId =
            paymentId;

        InvoiceId =
            invoiceId;

        AllocatedAmount =
            allocatedAmount;

        Remarks =
            remarks;
    }

    public void Update(
        decimal allocatedAmount,
        string? remarks)
    {
        AllocatedAmount =
            allocatedAmount;

        Remarks =
            remarks;
    }
}