using FleetOS.Domain.Common;
using FleetOS.Domain.Entities.Customers;
using FleetOS.Domain.Entities.Trips;
using FleetOS.Domain.Enums;

namespace FleetOS.Domain.Entities.Billings;

public sealed class Invoice
    : BaseEntity<Guid>
{
    public Guid TripId
    {
        get;
        private set;
    }

    public Guid CustomerId
    {
        get;
        private set;
    }

    public string InvoiceNumber
    {
        get;
        private set;
    } = null!;

    public DateOnly InvoiceDate
    {
        get;
        private set;
    }

    public DateOnly DueDate
    {
        get;
        private set;
    }

    public decimal FreightAmount
    {
        get;
        private set;
    }

    public decimal GSTAmount
    {
        get;
        private set;
    }

    public decimal TotalAmount
    {
        get;
        private set;
    }

    public decimal PaidAmount =>
        PaymentAllocations
            .Where(
                x => !x.IsDeleted)
            .Sum(
                x => x.AllocatedAmount);

    public decimal OutstandingAmount =>
        TotalAmount -
        PaidAmount;

    public DateTime? IssuedAt { get; private set; }
    public decimal PostedAdjustmentTotal { get; private set; }
    public decimal CreditBalance => Math.Max(0, PaidAmount - TotalAmount);

    public InvoiceStatusEnum Status
    {
        get;
        private set;
    }

    public string? Remarks
    {
        get;
        private set;
    }

    public Trip Trip
    {
        get;
        private set;
    } = null!;

    public Customer Customer
    {
        get;
        private set;
    } = null!;

    public ICollection<PaymentAllocation>
        PaymentAllocations
    {
        get;
        private set;
    } = [];

    private Invoice()
    {
    }

    public Invoice(
        Guid tripId,
        Guid customerId,
        string invoiceNumber,
        DateOnly invoiceDate,
        DateOnly dueDate,
        decimal freightAmount,
        decimal gstAmount,
        string? remarks,
        string? createdBy = "System")
    {
        if (tripId == Guid.Empty)
            throw new ArgumentException(
                "Trip Id is required.");

        if (customerId == Guid.Empty)
            throw new ArgumentException(
                "Customer Id is required.");

        if (freightAmount < 0)
            throw new ArgumentException(
                "Freight amount is invalid.");

        if (gstAmount < 0)
            throw new ArgumentException(
                "GST amount is invalid.");

        Id = Guid.NewGuid();

        TripId = tripId;

        CustomerId = customerId;

        InvoiceNumber =
            invoiceNumber;

        InvoiceDate =
            invoiceDate;

        DueDate =
            dueDate;

        FreightAmount =
            freightAmount;

        GSTAmount =
            gstAmount;

        TotalAmount =
            freightAmount +
            gstAmount;

        Remarks =
            remarks;

        Status =
            InvoiceStatusEnum.Draft;

        SetCreated(
            createdBy);
    }

    public void Update(
        DateOnly dueDate,
        decimal freightAmount,
        decimal gstAmount,
        string? remarks,
        string? updatedBy =
            "System")
    {
        DueDate =
            dueDate;

        FreightAmount =
            freightAmount;

        GSTAmount =
            gstAmount;

        TotalAmount = freightAmount + gstAmount + PostedAdjustmentTotal;

        Remarks =
            remarks;

        RefreshStatus(
            updatedBy);

        SetUpdated(
            updatedBy);
    }

    public void PostAdjustment(decimal delta, string actor)
    {
        PostedAdjustmentTotal += delta;
        TotalAmount += delta;
        RefreshStatus(actor);
    }

    public void Issue(string actor)
    {
        IssuedAt ??= DateTime.UtcNow;
        RefreshStatus(actor);
    }

    public void RefreshStatus(
        string? updatedBy =
            "System")
    {
        if (Status ==
            InvoiceStatusEnum.Cancelled)
        {
            return;
        }

        var paid = PaidAmount;
        if (paid > 0)
            IssuedAt ??= DateTime.UtcNow;

        if (!IssuedAt.HasValue)
            Status = InvoiceStatusEnum.Draft;
        else if (TotalAmount - paid <= 0)
        {
            Status =
                InvoiceStatusEnum.Paid;
        }
        else if (paid > 0)
        {
            Status =
                InvoiceStatusEnum.PartiallyPaid;
        }
        else if (
            DueDate <
            DateOnly.FromDateTime(
                DateTime.UtcNow))
        {
            Status =
                InvoiceStatusEnum.Overdue;
        }
        else
        {
            Status = InvoiceStatusEnum.Generated;
        }

        SetUpdated(
            updatedBy);
    }

    public void RecalculatePaymentStatus(
        string? updatedBy =
            "System")
    {
        RefreshStatus(
            updatedBy);
    }
}