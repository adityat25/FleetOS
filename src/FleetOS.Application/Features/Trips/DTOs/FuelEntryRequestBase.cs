using FleetOS.Domain.Enums;

namespace FleetOS.Application.Features.Trips.DTOs;

public abstract class FuelEntryRequestBase
{
    public Guid TripId
    {
        get;
        set;
    }

    public Guid VehicleId
    {
        get;
        set;
    }

    public Guid DriverId
    {
        get;
        set;
    }

    public Guid?
        VehicleOdometerHistoryId
    {
        get;
        set;
    }

    public DateTime FuelDate
    {
        get;
        set;
    }

    public string? FuelStationName
    {
        get;
        set;
    }

    public string? FuelStationLocation
    {
        get;
        set;
    }

    public decimal QuantityLiters
    {
        get;
        set;
    }

    public decimal RatePerLiter
    {
        get;
        set;
    }

    public PaymentModeEnum PaymentMode
    {
        get;
        set;
    }

    public string? ReferenceNumber
    {
        get;
        set;
    }

    public string? Remarks
    {
        get;
        set;
    }
}

public sealed class CreateFuelEntryRequest
    : FuelEntryRequestBase
{
}

public sealed class UpdateFuelEntryRequest
    : FuelEntryRequestBase
{
}
