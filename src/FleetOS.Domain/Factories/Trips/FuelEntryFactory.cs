using FleetOS.Domain.Entities.Trips;
using FleetOS.Domain.Enums;

namespace FleetOS.Domain.Factories.Trips;

public static class FuelEntryFactory
{
    public static FuelEntry Create(
        Guid tripId,
        Guid truckId,
        Guid driverId,
        Guid? truckOdometerHistoryId,
        DateTime fuelDate,
        string? fuelStationName,
        string? fuelStationLocation,
        decimal quantityLiters,
        decimal ratePerLiter,
        PaymentModeEnum paymentMode,
        string? referenceNumber,
        string? remarks,
        string? createdBy = "System")
    {
        if (tripId == Guid.Empty)
            throw new ArgumentException(
                "Trip Id is required.");

        if (truckId == Guid.Empty)
            throw new ArgumentException(
                "Truck Id is required.");

        if (driverId == Guid.Empty)
            throw new ArgumentException(
                "Driver Id is required.");

        if (quantityLiters <= 0)
            throw new ArgumentException(
                "Quantity must be greater than zero.");

        if (ratePerLiter <= 0)
            throw new ArgumentException(
                "Rate must be greater than zero.");

        return new FuelEntry(
            tripId,
            truckId,
            driverId,
            truckOdometerHistoryId,
            fuelDate,
            fuelStationName,
            fuelStationLocation,
            quantityLiters,
            ratePerLiter,
            paymentMode,
            referenceNumber,
            remarks,
            createdBy);
    }
}