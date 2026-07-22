using FleetOS.Domain.Enums;


namespace FleetOS.Application.Features.Trucks.DTOs;

public class TruckOdometerDto
{
    public Guid Id
    {
        get;
        set;
    }

    public Guid TruckId
    {
        get;
        set;
    }

    public string TruckNumber
    {
        get;
        set;
    } = null!;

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
