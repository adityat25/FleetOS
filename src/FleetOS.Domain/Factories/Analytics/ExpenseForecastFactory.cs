using FleetOS.Domain.Entities.Analytics;

namespace FleetOS.Domain.Factories.Analytics;

public static class ExpenseForecastFactory
{
    public static ExpenseForecast Create(
        Guid truckId,
        int year,
        int month,
        decimal expense,
        decimal confidence)
    {
        return new ExpenseForecast(
            truckId,
            year,
            month,
            expense,
            confidence,
            DateTime.UtcNow);
    }
}
