using FleetOS.Domain.Entities.Trips;
using FleetOS.Domain.Enums;

namespace FleetOS.Domain.Factories.Trips;

public static class TripFactory
{
    public static Trip Create(
        string tripNumber,
        Guid customerId,
        Guid truckId,
        Guid driverId,
        Guid? routeId,
        string sourceLocation,
        string destinationLocation,
        DateTime bookingDate,
        decimal freightAmount,
        decimal loadWeight,
        WeightUnitEnum weightUnit,
        TripTypeEnum tripType,
        string? createdBy = "System")
    {
        Validate(
            tripNumber,
            customerId,
            truckId,
            driverId,
            sourceLocation,
            destinationLocation,
            freightAmount,
            loadWeight);

        return new Trip(
            tripNumber,
            customerId,
            truckId,
            driverId,
            routeId,
            sourceLocation,
            destinationLocation,
            bookingDate,
            freightAmount,
            loadWeight,
            weightUnit,
            tripType,
            createdBy);
    }

    private static void Validate(
        string tripNumber,
        Guid customerId,
        Guid truckId,
        Guid driverId,
        string sourceLocation,
        string destinationLocation,
        decimal freightAmount,
        decimal loadWeight)
    {
        if (string.IsNullOrWhiteSpace(
                tripNumber))
            throw new ArgumentException(
                "Trip number is required.");

        if (customerId == Guid.Empty)
            throw new ArgumentException(
                "Customer is required.");

        if (truckId == Guid.Empty)
            throw new ArgumentException(
                "Truck is required.");

        if (driverId == Guid.Empty)
            throw new ArgumentException(
                "Driver is required.");

        if (string.IsNullOrWhiteSpace(
                sourceLocation))
            throw new ArgumentException(
                "Source location is required.");

        if (string.IsNullOrWhiteSpace(
                destinationLocation))
            throw new ArgumentException(
                "Destination location is required.");

        if (freightAmount < 0)
            throw new ArgumentException(
                "Invalid freight amount.");

        if (loadWeight < 0)
            throw new ArgumentException(
                "Invalid load weight.");
    }
}