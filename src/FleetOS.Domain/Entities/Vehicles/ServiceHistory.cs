using FleetOS.Domain.Common;
using FleetOS.Domain.Enums;

namespace FleetOS.Domain.Entities.Vehicles;

public sealed class ServiceHistory : BaseEntity<Guid>
{
    public Guid VehicleId { get; private set; }

    public Guid? VehicleOdometerHistoryId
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

    public Vehicle Vehicle
    {
        get;
        private set;
    } = null!;

    public VehicleOdometerHistory?
        VehicleOdometerHistory
    {
        get;
        private set;
    }

    private ServiceHistory()
    {
    }

    public ServiceHistory(
        Guid vehicleId,
        Guid? vehicleOdometerHistoryId,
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
        if (vehicleId == Guid.Empty)
        {
            throw new ArgumentException(
                "Vehicle is required.");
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

        VehicleId = vehicleId;

        VehicleOdometerHistoryId =
            vehicleOdometerHistoryId;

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
        Guid? vehicleOdometerHistoryId,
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
        VehicleOdometerHistoryId =
            vehicleOdometerHistoryId;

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