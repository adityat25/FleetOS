using FleetOS.Application.Authentication;

namespace FleetOS.Application.Features.Vehicles.DTOs;

public sealed class VehicleDetailDto : VehicleDto
{
    public string? ChassisNumber { get; set; }
    public string? EngineNumber { get; set; }
    public DateOnly? PurchaseDate { get; set; }

    [OperationalCost]
    public decimal PurchasePrice { get; set; }

    public bool IsDeleted { get; set; }
    public DateTime CreatedOn { get; set; }
    public DateTime? ModifiedOn { get; set; }
}
