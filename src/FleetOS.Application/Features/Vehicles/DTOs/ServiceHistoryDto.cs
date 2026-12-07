using FleetOS.Application.Authentication;
using FleetOS.Domain.Enums;

namespace FleetOS.Application.Features.Vehicles.DTOs;

public class ServiceHistoryDto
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
    } = string.Empty;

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

    [OperationalCost]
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

    [OperationalCost]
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

    public bool IsServiceDue
    {
        get;
        set;
    }
}