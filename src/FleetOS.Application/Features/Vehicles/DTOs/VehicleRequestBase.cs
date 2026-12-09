using System.ComponentModel.DataAnnotations;
using FleetOS.Domain.Enums;

namespace FleetOS.Application.Features.Vehicles.DTOs;

public abstract class VehicleRequestBase
{
    public VehicleTypeEnum? VehicleType { get; set; }
    [Range(1, 7)] public int? VehicleTypeId { get; set; }
    [MaxLength(100)] public string? EngineVariant { get; set; }
    [MaxLength(100)] public string? OperatingProfile { get; set; }
    public bool UpdateMaintenanceApplicability { get; set; }
    public VehicleOwnershipTypeEnum OwnershipType { get; set; }

    [Required, StringLength(50)]
    public string VehicleNumber { get; set; } = null!;

    [StringLength(50)]
    public string? RegistrationNumber { get; set; }

    [StringLength(100)]
    public string? ChassisNumber { get; set; }

    [StringLength(100)]
    public string? EngineNumber { get; set; }

    [Required, StringLength(100)]
    public string Manufacturer { get; set; } = null!;

    [Required, StringLength(100)]
    public string Model { get; set; } = null!;

    public int ManufacturingYear { get; set; }
    public FuelTypeEnum? FuelType { get; set; }
    public VehicleCategoryEnum? VehicleCategory { get; set; }
    public decimal? CapacityTon { get; set; }
    public int? SeatCapacity { get; set; }
    public DateOnly? PurchaseDate { get; set; }
    public decimal PurchasePrice { get; set; }
}

public sealed class CreateVehicleRequest : VehicleRequestBase
{
}

public sealed class UpdateVehicleRequest : VehicleRequestBase
{
}
