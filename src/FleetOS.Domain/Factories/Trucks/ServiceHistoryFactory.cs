using FleetOS.Domain.Entities.Trucks;
using FleetOS.Domain.Enums;

namespace FleetOS.Domain.Factories.Trucks;

public static class ServiceHistoryFactory
{
    public static ServiceHistory Create(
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
        Validate(
            truckId,
            serviceCost,
            nextServiceKm);

        return new ServiceHistory(
            truckId,
            truckOdometerHistoryId,
            serviceDate,
            serviceType,
            vendorName,
            description,
            serviceCost,
            nextServiceDate,
            nextServiceKm,
            invoiceNumber,
            remarks,
            createdBy);
    }

    private static void Validate(
        Guid truckId,
        decimal serviceCost,
        long? nextServiceKm)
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
    }
}