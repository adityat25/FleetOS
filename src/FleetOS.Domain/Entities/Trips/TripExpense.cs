using FleetOS.Domain.Common;
using FleetOS.Domain.Enums;

namespace FleetOS.Domain.Entities.Trips;

public sealed class TripExpense : BaseEntity<Guid>
{
    public Guid TripId { get; private set; }

    public TripExpenseTypeEnum ExpenseType { get; private set; }

    public DateTime ExpenseDate { get; private set; }

    public decimal Amount { get; private set; }

    public string? Description { get; private set; }

    public string? ReceiptNumber { get; private set; }

    public Trip Trip { get; private set; } = null!;

    private TripExpense()
    {
    }

    public TripExpense(
        Guid tripId,
        TripExpenseTypeEnum expenseType,
        DateTime expenseDate,
        decimal amount,
        string? description,
        string? receiptNumber,
        string? createdBy = "System")
    {
        if (tripId == Guid.Empty)
            throw new ArgumentException(
                "Trip Id is required.");

        if (amount <= 0)
            throw new ArgumentException(
                "Amount must be greater than zero.");

        Id = Guid.NewGuid();

        TripId = tripId;

        ExpenseType = expenseType;

        ExpenseDate = expenseDate;

        Amount = amount;

        Description = description;

        ReceiptNumber = receiptNumber;

        SetCreated(createdBy);
    }

    public void Update(
        TripExpenseTypeEnum expenseType,
        DateTime expenseDate,
        decimal amount,
        string? description,
        string? receiptNumber,
        string? updatedBy = "System")
    {
        ExpenseType = expenseType;

        ExpenseDate = expenseDate;

        Amount = amount;

        Description = description;

        ReceiptNumber = receiptNumber;

        SetUpdated(updatedBy);
    }
}