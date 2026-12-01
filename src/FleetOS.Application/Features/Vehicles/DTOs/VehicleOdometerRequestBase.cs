using FleetOS.Domain.Enums;

namespace FleetOS.Application.Features.VehicleOdometers.DTOs;

public class VehicleOdometerRequestBase
{
    public DateTime ReadingDate
    {
        get;
        set;
    }

    public long OdometerReading
    {
        get;
        set;
    }

    public OdometerSourceTypeEnum SourceType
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

public sealed class CreateVehicleOdometerRequest
    : VehicleOdometerRequestBase
{
    public Guid VehicleId
    {
        get;
        set;
    }
}

public sealed class UpdateVehicleOdometerRequest
    : VehicleOdometerRequestBase
{
}