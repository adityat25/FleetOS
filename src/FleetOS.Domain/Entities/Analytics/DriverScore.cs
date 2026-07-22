using FleetOS.Domain.Common;
using FleetOS.Domain.Entities.Drivers;

    namespace FleetOS.Domain.Entities.Analytics;

    public class DriverScore : BaseEntity<Guid>
    {
        public Guid DriverId { get; private set; }

        public int TripsCompleted { get; private set; }

        public decimal RevenueGenerated { get; private set; }

        public int BreakdownCount { get; private set; }

        public decimal FuelEfficiency { get; private set; }

        public decimal EfficiencyScore { get; private set; }

        public DateTime CalculatedAt { get; private set; }

        public Driver Driver { get; private set; } = null!;
    }
