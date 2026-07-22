using FleetOS.Domain.Common;
using FleetOS.Domain.Entities.Trucks;

namespace FleetOS.Domain.Entities.Analytics;

public class ExpenseForecast : BaseEntity<Guid>
{
    public Guid TruckId { get; private set; }

    public int ForecastYear { get; private set; }

    public int ForecastMonth { get; private set; }

    public decimal PredictedExpense { get; private set; }

    public decimal ConfidenceScore { get; private set; }

    public DateTime GeneratedAt { get; private set; }

    public Truck Truck { get; private set; } = null!;
}