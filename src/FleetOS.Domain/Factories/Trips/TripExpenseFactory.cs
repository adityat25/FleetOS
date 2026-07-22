using FleetOS.Domain.Entities.Trips;
using FleetOS.Domain.Enums;

namespace FleetOS.Domain.Factories.Trips;

public static class TripExpenseFactory
{
    public static TripExpense Create(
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

        return new TripExpense(
            tripId,
            expenseType,
            expenseDate,
            amount,
            description,
            receiptNumber,
            createdBy);
    }
}