using FleetOS.Domain.Enums;

namespace FleetOS.Application.Features.Trucks.DTOs;

public class TruckDto
{
    public Guid Id { get; set; }

    public string TruckNumber { get; set; }
        = string.Empty;

    public string RegistrationNumber { get; set; }
        = string.Empty;

    public string Manufacturer { get; set; }
        = string.Empty;

    public string Model { get; set; }
        = string.Empty;

    public int ManufacturingYear { get; set; }

    public decimal CapacityTon { get; set; }

    public TruckOwnershipTypeEnum OwnershipType { get; set; }

    public FuelTypeEnum FuelType { get; set; }

    public TruckOwnershipTypeEnum TruckCategory { get; set; }

    public TruckOwnershipTypeEnum Status { get; set; }
}