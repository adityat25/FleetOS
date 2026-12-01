using FleetOS.Domain.Enums;

namespace FleetOS.Application.Features.Vehicles.DTOs;

public class ServiceHistoryRequestBase
{
    public Guid VehicleId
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

    public DateTime ServiceDate
    {
        get;
        set;
    }

    public ServiceTypeEnum ServiceType
    {
        get;
        set;
    }

    public string? VendorName
    {
        get;
        set;
    }

    public string? Description
    {
        get;
        set;
    }

    public decimal ServiceCost
    {
        get;
        set;
    }

    public DateOnly?
        NextServiceDate
    {
        get;
        set;
    }

    public long?
        NextServiceKm
    {
        get;
        set;
    }

    public string? InvoiceNumber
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
public sealed class
    CreateServiceHistoryRequest
    : ServiceHistoryRequestBase
{
}
public sealed class
    UpdateServiceHistoryRequest
    : ServiceHistoryRequestBase
{
}
