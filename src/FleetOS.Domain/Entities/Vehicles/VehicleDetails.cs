using FleetOS.Domain.Enums;

namespace FleetOS.Domain.Entities.Vehicles;

public sealed record VehicleDetails(
    VehicleTypeEnum VehicleType,
    VehicleOwnershipTypeEnum OwnershipType,
    string VehicleNumber,
    string? RegistrationNumber,
    string? ChassisNumber,
    string? EngineNumber,
    string Manufacturer,
    string Model,
    int ManufacturingYear,
    FuelTypeEnum? FuelType,
    VehicleCategoryEnum? VehicleCategory,
    decimal? CapacityTon,
    int? SeatCapacity,
    DateOnly? PurchaseDate,
    decimal PurchasePrice);
