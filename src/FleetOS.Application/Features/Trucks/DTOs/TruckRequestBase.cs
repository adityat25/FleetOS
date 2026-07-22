using FleetOS.Domain.Enums;

namespace FleetOS.Application.Features.Trucks.DTOs
{
    public class TruckRequestBase
    {
        public TruckOwnershipTypeEnum OwnershipType { get; set; }

        public string TruckNumber { get; set; } = null!;

        public string RegistrationNumber { get; set; } = null!;

        public string ChassisNumber { get; set; } = null!;

        public string EngineNumber { get; set; } = null!;

        public string Manufacturer { get; set; } = null!;

        public string Model { get; set; } = null!;

        public int ManufacturingYear { get; set; }

        public FuelTypeEnum FuelType { get; set; }

        public TruckCategoryEnum TruckCategory { get; set; }

        public decimal CapacityTon { get; set; }

        public DateOnly? PurchaseDate { get; set; }

        public decimal PurchasePrice { get; set; }
    }

    public class CreateTruckRequest : TruckRequestBase
    {
    }

    public class UpdateTruckRequest : TruckRequestBase
    {
    }
}
