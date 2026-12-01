using FleetOS.Application.Authentication;
using FleetOS.Domain.Enums;
using Microsoft.VisualBasic.FileIO;

namespace FleetOS.Application.Features.Trucks.DTOs;

public class TruckDetailDto
{
    public Guid Id { get; set; }

    public TruckOwnershipTypeEnum OwnershipType { get; set; }

    public string TruckNumber { get; set; }
        = string.Empty;

    public string RegistrationNumber { get; set; }
        = string.Empty;

    public string ChassisNumber { get; set; }
        = string.Empty;

    public string EngineNumber { get; set; }
        = string.Empty;

    public string Manufacturer { get; set; }
        = string.Empty;

    public string Model { get; set; }
        = string.Empty;

    public int ManufacturingYear { get; set; }

    public FuelTypeEnum FuelType { get; set; }

    public TruckCategoryEnum TruckCategory { get; set; }

    public decimal CapacityTon { get; set; }

    public DateOnly? PurchaseDate { get; set; }

    [OperationalCost]
    public decimal PurchasePrice { get; set; }

    public TruckStatusEnum Status { get; set; }

    public bool IsDeleted { get; set; }

    public DateTime CreatedOn { get; set; }

    public DateTime? ModifiedOn { get; set; }
}
