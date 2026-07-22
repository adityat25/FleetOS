using FleetOS.Domain.Entities.Trucks;

namespace FleetOS.Domain.Factories;

public static class DriverAssignmentFactory
{
    public static DriverAssignment Create(
        Guid driverId,
        Guid truckId,
        DateTime assignedDate,
        string? remarks,
        string? createdBy = "System")
    {
        Validate(
            driverId,
            truckId,
            assignedDate);

        return new DriverAssignment(
            driverId,
            truckId,
            assignedDate,
            remarks,
            createdBy);
    }

    private static void Validate(
        Guid driverId,
        Guid truckId,
        DateTime assignedDate)
    {
        if (driverId == Guid.Empty)
        {
            throw new ArgumentException(
                "Driver is required.",
                nameof(driverId));
        }

        if (truckId == Guid.Empty)
        {
            throw new ArgumentException(
                "Truck is required.",
                nameof(truckId));
        }

        if (assignedDate > DateTime.UtcNow.AddDays(1))
        {
            throw new ArgumentException(
                "Assigned date cannot be in the future.",
                nameof(assignedDate));
        }
    }
}