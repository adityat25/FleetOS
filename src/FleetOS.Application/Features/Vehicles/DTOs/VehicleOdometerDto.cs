using FleetOS.Domain.Enums;


namespace FleetOS.Application.Features.Vehicles.DTOs;

public class VehicleOdometerDto
{
    public Guid Id
    {
        get;
        set;
    }
    public bool IsActive { get; set; }

    public Guid VehicleId
    {
        get;
        set;
    }

    public string VehicleNumber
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
