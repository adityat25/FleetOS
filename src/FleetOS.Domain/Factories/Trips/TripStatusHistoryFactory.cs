using FleetOS.Domain.Entities.Trips;
using FleetOS.Domain.Enums;

namespace FleetOS.Domain.Factories.Trips;

public static class TripStatusHistoryFactory
{
    public static TripStatusHistory Create(
        Guid tripId,
        TripStatusEnum status,
        string? remarks = null,
        string? createdBy = "System")
    {
        return new TripStatusHistory(
            tripId,
            status,
            DateTime.UtcNow,
            remarks,
            createdBy);
    }
}