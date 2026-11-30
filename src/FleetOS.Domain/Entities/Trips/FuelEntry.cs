using FleetOS.Domain.Common;
using FleetOS.Domain.Entities.Drivers;
using FleetOS.Domain.Entities.Trucks;
using FleetOS.Domain.Enums;

namespace FleetOS.Domain.Entities.Trips;

public sealed class FuelEntry : BaseEntity<Guid>
{
    public Guid TripId { get; private set; }

    public Guid TruckId { get; private set; }

    public Guid DriverId { get; private set; }

    public Guid? TruckOdometerHistoryId { get; private set; }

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

    public Truck Truck { get; private set; } = null!;

    public Driver Driver { get; private set; } = null!;

    public TruckOdometerHistory?
        TruckOdometerHistory
    {
        get;
        private set;
    }

    private FuelEntry()
    {
    }

    public FuelEntry(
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

        Id = Guid.NewGuid();

        TripId = tripId;

        TruckId = truckId;

        DriverId = driverId;

        TruckOdometerHistoryId =
            truckOdometerHistoryId;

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
        Guid? truckOdometerHistoryId,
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
        TruckOdometerHistoryId =
            truckOdometerHistoryId;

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