using FleetOS.Domain.Entities.Trucks;
using FleetOS.Domain.Enums;

namespace FleetOS.Domain.Factories.Trucks;

public static class TruckBreakdownFactory
{
    public static TruckBreakdown Create(
        Guid truckId,
        Guid? tripId,
        BreakdownTypeEnum breakdownType,
        DateTime breakdownDate,
        string? location,
        string? reason,
        decimal repairCost,
        decimal downtimeHours,
        string? remarks,
        string? createdBy)
    {
        return new TruckBreakdown(
            truckId,
            tripId,
            breakdownType,
            breakdownDate,
            location,
            reason,
            repairCost,
            downtimeHours,
            remarks,
            createdBy);
    }
}