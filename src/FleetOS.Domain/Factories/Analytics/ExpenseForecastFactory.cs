using FleetOS.Domain.Entities.Analytics;

namespace FleetOS.Domain.Factories.Analytics;

public static class ExpenseForecastFactory
{
    public static ExpenseForecast Create(
        Guid truckId,
        int year,
        int month,
        decimal predictedExpense,
        decimal confidenceScore,
        string? createdBy)
    {
        return new ExpenseForecast(
            truckId,
            year,
            month,
            predictedExpense,
            confidenceScore,
            createdBy);
    }
}