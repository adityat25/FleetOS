using FleetOS.Domain.Enums;

namespace FleetOS.Application.Features.Vehicles.DTOs;

public class VehicleDto
{
    public Guid Id { get; set; }
    public bool IsActive { get; set; }
    public VehicleTypeEnum VehicleType { get; set; }
    public int VehicleTypeId { get; set; }
    public string? EngineVariant { get; set; }
    public string? OperatingProfile { get; set; }
    public string VehicleNumber { get; set; } = string.Empty;
    public string? RegistrationNumber { get; set; }
    public string Manufacturer { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public int ManufacturingYear { get; set; }
    public decimal? CapacityTon { get; set; }
    public int? SeatCapacity { get; set; }
    public VehicleOwnershipTypeEnum OwnershipType { get; set; }
    public FuelTypeEnum? FuelType { get; set; }
    public VehicleCategoryEnum? VehicleCategory { get; set; }
    public VehicleStatusEnum Status { get; set; }
}
