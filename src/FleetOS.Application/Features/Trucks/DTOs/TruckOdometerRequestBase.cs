using FleetOS.Domain.Enums;

namespace FleetOS.Application.Features.TruckOdometers.DTOs;

public class TruckOdometerRequestBase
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

public sealed class CreateTruckOdometerRequest
    : TruckOdometerRequestBase
{
    public Guid TruckId
    {
        get;
        set;
    }
}

public sealed class UpdateTruckOdometerRequest
    : TruckOdometerRequestBase
{
}