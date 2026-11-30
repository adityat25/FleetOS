using FleetOS.Domain.Common;
using FleetOS.Domain.Entities.Customers;
using FleetOS.Domain.Enums;

namespace FleetOS.Domain.Entities.Billings;

public sealed class Payment
    : BaseEntity<Guid>
{
    public Guid CustomerId
    {
        get;
        private set;
    }

    public string PaymentNumber
    {
        get;
        private set;
    } = null!;

    public DateOnly PaymentDate
    {
        get;
        private set;
    }

    public decimal TotalAmount
    {
        get;
        private set;
    }

    public PaymentModeEnum PaymentMode
    {
        get;
        private set;
    }

    public string? ReferenceNumber
    {
        get;
        private set;
    }

    public string? Remarks
    {
        get;
        private set;
    }

    public Customer Customer
    {
        get;
        private set;
    } = null!;

    public ICollection<
        PaymentAllocation>
        Allocations
    {
        get;
        private set;
    } = [];

    public decimal AllocatedAmount =>
        Allocations
            .Where(
                x => !x.IsDeleted)
            .Sum(
                x => x.AllocatedAmount);

    public decimal UnallocatedAmount =>
        TotalAmount -
        AllocatedAmount;

    private Payment()
    {
    }

    public Payment(
        Guid customerId,
        string paymentNumber,
        DateOnly paymentDate,
        decimal totalAmount,
        PaymentModeEnum paymentMode,
        string? referenceNumber,
        string? remarks,
        string? createdBy = "System")
    {
        if (customerId == Guid.Empty)
        {
            throw new ArgumentException(
                "Customer is required.");
        }

        if (totalAmount <= 0)
        {
            throw new ArgumentException(
                "Payment amount must be greater than zero.");
        }

        if (string.IsNullOrWhiteSpace(
                paymentNumber))
        {
            throw new ArgumentException(
                "Payment number is required.");
        }

        Id = Guid.NewGuid();

        CustomerId =
            customerId;

        PaymentNumber =
            paymentNumber;

        PaymentDate =
            paymentDate;

        TotalAmount =
            totalAmount;

        PaymentMode =
            paymentMode;

        ReferenceNumber =
            referenceNumber;

        Remarks =
            remarks;

        SetCreated(
            createdBy);
    }

    public void Update(
        DateOnly paymentDate,
        PaymentModeEnum paymentMode,
        string? referenceNumber,
        string? remarks,
        string? updatedBy = "System")
    {
        PaymentDate =
            paymentDate;

        PaymentMode =
            paymentMode;

        ReferenceNumber =
            referenceNumber;

        Remarks =
            remarks;

        SetUpdated(
            updatedBy);
    }

    public bool CanAllocate(
        decimal amount)
    {
        return
            UnallocatedAmount >= amount;
    }
}