using FleetOS.Domain.Common;
using FleetOS.Domain.Entities.Vehicles;

namespace FleetOS.Domain.Entities.Analytics;

public class ExpenseForecast : BaseEntity<Guid>
{
    public Guid VehicleId { get; private set; }

    public int ForecastYear { get; private set; }

    public int ForecastMonth { get; private set; }

    public decimal PredictedExpense { get; private set; }

    public decimal ConfidenceScore { get; private set; }

    public DateTime GeneratedAt { get; private set; }

    public Vehicle Vehicle { get; private set; } = null!;
    private ExpenseForecast()
    {
    }
    public ExpenseForecast(
        Guid vehicleId,
        int forecastYear,
        int forecastMonth,
        decimal predictedExpense,
        decimal confidenceScore,
        string? createdBy)
    {
        Id = Guid.NewGuid();

        VehicleId =
            vehicleId;

        ForecastYear =
            forecastYear;

        ForecastMonth =
            forecastMonth;

        PredictedExpense =
            predictedExpense;

        ConfidenceScore =
            confidenceScore;

        GeneratedAt =
            DateTime.UtcNow;

        SetCreated(createdBy);
    }
    public void UpdateForecast(
    decimal predictedExpense,
    decimal confidenceScore,
    string? updatedBy)
    {
        PredictedExpense =
            predictedExpense;

        ConfidenceScore =
            confidenceScore;

        GeneratedAt =
            DateTime.UtcNow;

        SetUpdated(updatedBy);
    }

}