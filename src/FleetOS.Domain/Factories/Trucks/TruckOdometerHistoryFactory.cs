using FleetOS.Domain.Entities.Trucks;
using FleetOS.Domain.Enums;

namespace FleetOS.Domain.Factories.Trucks;

public static class TruckOdometerHistoryFactory
{
    public static TruckOdometerHistory Create(
        Guid truckId,
        DateTime readingDate,
        long odometerReading,
        OdometerSourceTypeEnum sourceType,
        string? remarks,
        string? createdBy)
    {
        if (truckId == Guid.Empty)
        {
            throw new ArgumentException(
                "Truck is required.");
        }

        if (odometerReading <= 0)
        {
            throw new ArgumentException(
                "Invalid odometer reading.");
        }

        return new TruckOdometerHistory(
            truckId,
            readingDate,
            odometerReading,
            sourceType,
            remarks,
            createdBy);
    }
}