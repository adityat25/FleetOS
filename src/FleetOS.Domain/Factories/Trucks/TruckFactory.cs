using FleetOS.Domain.Entities.Trucks;
using FleetOS.Domain.Enums;

namespace FleetOS.Domain.Factories;

public static class TruckFactory
{
    public static Truck Create(
        TruckOwnershipTypeEnum ownershipType,
        string truckNumber,
        string registrationNumber,
        string chassisNumber,
        string engineNumber,
        string manufacturer,
        string model,
        int manufacturingYear,
        FuelTypeEnum fuelType,
        TruckCategoryEnum truckCategory,
        decimal capacityTon,
        DateOnly? purchaseDate,
        decimal purchasePrice,
        string? createdBy = "System")
    {
        Validate(
            truckNumber,
            registrationNumber,
            manufacturingYear,
            capacityTon);

        return new Truck(
            ownershipType,
            truckNumber,
            registrationNumber,
            chassisNumber,
            engineNumber,
            manufacturer,
            model,
            manufacturingYear,
            fuelType,
            truckCategory,
            capacityTon,
            purchaseDate,
            purchasePrice,
            createdBy);
    }

    private static void Validate(
        string truckNumber,
        string registrationNumber,
        int manufacturingYear,
        decimal capacityTon)
    {
        if (string.IsNullOrWhiteSpace(truckNumber))
        {
            throw new ArgumentException(
                "Truck number is required.",
                nameof(truckNumber));
        }

        if (string.IsNullOrWhiteSpace(registrationNumber))
        {
            throw new ArgumentException(
                "Registration number is required.",
                nameof(registrationNumber));
        }

        if (capacityTon <= 0)
        {
            throw new ArgumentException(
                "Capacity must be greater than zero.",
                nameof(capacityTon));
        }

        if (manufacturingYear < 1990 ||
            manufacturingYear > DateTime.UtcNow.Year + 1)
        {
            throw new ArgumentException(
                "Invalid manufacturing year.",
                nameof(manufacturingYear));
        }
    }
}