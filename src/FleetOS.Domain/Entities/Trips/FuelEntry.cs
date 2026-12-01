using FleetOS.Domain.Common;
using FleetOS.Domain.Entities.Drivers;
using FleetOS.Domain.Entities.Vehicles;
using FleetOS.Domain.Enums;

namespace FleetOS.Domain.Entities.Trips;

public sealed class FuelEntry : BaseEntity<Guid>
{
    public Guid TripId { get; private set; }

    public Guid VehicleId { get; private set; }

    public Guid DriverId { get; private set; }

    public Guid? VehicleOdometerHistoryId { get; private set; }

    public DateTime FuelDate { get; private set; }

    public string? FuelStationName { get; private set; }

    public string? FuelStationLocation { get; private set; }

    public decimal QuantityLiters { get; private set; }

    public decimal RatePerLiter { get; private set; }

    public decimal TotalAmount { get; private set; }

    public PaymentModeEnum PaymentMode { get; private set; }

    public string? ReferenceNumber { get; private set; }

    public string? Remarks { get; private set; }

    public Trip Trip { get; private set; } = null!;

    public Vehicle Vehicle { get; private set; } = null!;

    public Driver Driver { get; private set; } = null!;

    public VehicleOdometerHistory?
        VehicleOdometerHistory
    {
        get;
        private set;
    }

    private FuelEntry()
    {
    }

    public FuelEntry(
        Guid tripId,
        Guid vehicleId,
        Guid driverId,
        Guid? vehicleOdometerHistoryId,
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

        if (vehicleId == Guid.Empty)
            throw new ArgumentException(
                "Vehicle Id is required.");

        if (driverId == Guid.Empty)
            throw new ArgumentException(
                "Driver Id is required.");

        if (quantityLiters <= 0)
            throw new ArgumentException(
                "Quantity must be greater than zero.");

        if (ratePerLiter <= 0)
            throw new ArgumentException(
                "Rate must be greater than zero.");

        Id = Guid.NewGuid();

        TripId = tripId;

        VehicleId = vehicleId;

        DriverId = driverId;

        VehicleOdometerHistoryId =
            vehicleOdometerHistoryId;

        FuelDate = fuelDate;

        FuelStationName =
            fuelStationName;

        FuelStationLocation =
            fuelStationLocation;

        QuantityLiters =
            quantityLiters;

        RatePerLiter =
            ratePerLiter;

        TotalAmount =
            quantityLiters *
            ratePerLiter;

        PaymentMode =
            paymentMode;

        ReferenceNumber =
            referenceNumber;

        Remarks = remarks;

        SetCreated(createdBy);
    }

    public void Update(
        Guid? vehicleOdometerHistoryId,
        DateTime fuelDate,
        string? fuelStationName,
        string? fuelStationLocation,
        decimal quantityLiters,
        decimal ratePerLiter,
        PaymentModeEnum paymentMode,
        string? referenceNumber,
        string? remarks,
        string? updatedBy = "System")
    {
        VehicleOdometerHistoryId =
            vehicleOdometerHistoryId;

        FuelDate = fuelDate;

        FuelStationName =
            fuelStationName;

        FuelStationLocation =
            fuelStationLocation;

        QuantityLiters =
            quantityLiters;

        RatePerLiter =
            ratePerLiter;

        TotalAmount =
            quantityLiters *
            ratePerLiter;

        PaymentMode =
            paymentMode;

        ReferenceNumber =
            referenceNumber;

        Remarks = remarks;

        SetUpdated(updatedBy);
    }
}