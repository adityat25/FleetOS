using FleetOS.Domain.Entities.Analytics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FleetOS.Domain.Factories.Analytics
{
    public static class MaintenancePredictionFactory
    {
        public static MaintenancePrediction Create(
            Guid truckId,
            DateTime serviceDate,
            decimal riskScore,
            string reason,
            int remainingKm)
        {
            return new MaintenancePrediction(
                truckId,
                serviceDate,
                riskScore,
                reason,
                remainingKm,
                DateTime.UtcNow);
        }
    }
}
