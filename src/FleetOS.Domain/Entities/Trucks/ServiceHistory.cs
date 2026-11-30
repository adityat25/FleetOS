using FleetOS.Domain.Common;
using FleetOS.Domain.Enums;

namespace FleetOS.Domain.Entities.Trucks;

public sealed class ServiceHistory : BaseEntity<Guid>
{
    public Guid TruckId { get; private set; }

    public Guid? TruckOdometerHistoryId
    {
        get;
        private set;
    }

    public DateTime ServiceDate
    {
        get;
        private set;
    }

    public ServiceTypeEnum ServiceType
    {
        get;
        private set;
    }

    public string? VendorName
    {
        get;
        private set;
    }

    public string? Description
    {
        get;
        private set;
    }

    public decimal ServiceCost
    {
        get;
        private set;
    }

    public DateOnly? NextServiceDate
    {
        get;
        private set;
    }

    public long? NextServiceKm
    {
        get;
        private set;
    }

    public string? InvoiceNumber
    {
        get;
        private set;
    }

    public string? Remarks
    {
        get;
        private set;
    }

    public Truck Truck
    {
        get;
        private set;
    } = null!;

    public TruckOdometerHistory?
        TruckOdometerHistory
    {
        get;
        private set;
    }

    private ServiceHistory()
    {
    }

    public ServiceHistory(
        Guid truckId,
        Guid? truckOdometerHistoryId,
        DateTime serviceDate,
        ServiceTypeEnum serviceType,
        string? vendorName,
        string? description,
        decimal serviceCost,
        DateOnly? nextServiceDate,
        long? nextServiceKm,
        string? invoiceNumber,
        string? remarks,
        string? createdBy = "System")
    {
        if (truckId == Guid.Empty)
        {
            throw new ArgumentException(
                "Truck is required.");
        }

        if (serviceCost < 0)
        {
            throw new ArgumentException(
                "Invalid service cost.");
        }

        if (nextServiceKm < 0)
        {
            throw new ArgumentException(
                "Invalid next service KM.");
        }

        Id = Guid.NewGuid();

        TruckId = truckId;

        TruckOdometerHistoryId =
            truckOdometerHistoryId;

        ServiceDate = serviceDate;

        ServiceType = serviceType;

        VendorName = vendorName;

        Description = description;

        ServiceCost = serviceCost;

        NextServiceDate =
            nextServiceDate;

        NextServiceKm =
            nextServiceKm;

        InvoiceNumber =
            invoiceNumber;

        Remarks = remarks;

        SetCreated(createdBy);
    }

    public void Update(
        Guid? truckOdometerHistoryId,
        DateTime serviceDate,
        ServiceTypeEnum serviceType,
        string? vendorName,
        string? description,
        decimal serviceCost,
        DateOnly? nextServiceDate,
        long? nextServiceKm,
        string? invoiceNumber,
        string? remarks,
        string? updatedBy = "System")
    {
        TruckOdometerHistoryId =
            truckOdometerHistoryId;

        ServiceDate =
            serviceDate;

        ServiceType =
            serviceType;

        VendorName =
            vendorName;

        Description =
            description;

        ServiceCost =
            serviceCost;

        NextServiceDate =
            nextServiceDate;

        NextServiceKm =
            nextServiceKm;

        InvoiceNumber =
            invoiceNumber;

        Remarks =
            remarks;

        SetUpdated(updatedBy);
    }

    public bool IsServiceDue()
    {
        var today =
            DateOnly.FromDateTime(
                DateTime.UtcNow);

        if (NextServiceDate.HasValue &&
            NextServiceDate <= today)
        {
            return true;
        }

        return false;
    }
}