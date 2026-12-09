using FleetOS.Domain.Common;
using FleetOS.Domain.Entities.Analytics;
using FleetOS.Domain.Entities.Trips;
using FleetOS.Domain.Enums;

namespace FleetOS.Domain.Entities.Vehicles;

public sealed class Vehicle : BaseEntity<Guid>
{
    public VehicleTypeEnum VehicleType { get; private set; }
    public int VehicleTypeId { get; private set; }
    public Guid? MaintenanceTemplateId { get; private set; }
    public string? EngineVariant { get; private set; }
    public string? OperatingProfile { get; private set; }
    public Guid MaintenanceConfigurationRevision { get; private set; }
    public Guid MaintenanceInputVersion { get; private set; }
    public Guid? MaintenanceCalculatedVersion { get; private set; }
    public DateOnly? MaintenanceCalculatedOn { get; private set; }

    public void ConfigureMaintenance(Guid? templateId, string? variant, string? profile, string actor)
    {
        MaintenanceTemplateId = templateId;
        EngineVariant = variant;
        OperatingProfile = profile;
        MaintenanceConfigurationRevision = Guid.NewGuid();
        MaintenanceInputVersion = Guid.NewGuid();
        SetUpdated(actor);
    }

    public void MarkMaintenanceCalculated(DateOnly date)
    {
        MaintenanceCalculatedVersion = MaintenanceInputVersion;
        MaintenanceCalculatedOn = date;
    }
    public VehicleOwnershipTypeEnum OwnershipType { get; private set; }
    public string VehicleNumber { get; private set; } = null!;
    public string? RegistrationNumber { get; private set; }
    public string? ChassisNumber { get; private set; }
    public string? EngineNumber { get; private set; }
    public string Model { get; private set; } = null!;
    public string Manufacturer { get; private set; } = null!;
    public int ManufacturingYear { get; private set; }
    public FuelTypeEnum? FuelType { get; private set; }
    public VehicleCategoryEnum? VehicleCategory { get; private set; }
    public decimal? CapacityTon { get; private set; }
    public int? SeatCapacity { get; private set; }
    public DateOnly? PurchaseDate { get; private set; }
    public decimal PurchasePrice { get; private set; }
    public long CurrentOdometer { get; private set; }
    public VehicleStatusEnum VehicleStatus { get; private set; }

    public bool IsTowable => VehicleType is VehicleTypeEnum.Trailer or VehicleTypeEnum.Container;

    public bool UsesFuel => !IsTowable && FuelType is
        FuelTypeEnum.Diesel or FuelTypeEnum.Petrol or FuelTypeEnum.CNG or FuelTypeEnum.LNG;

    public ICollection<Trip> Trips { get; private set; } = [];
    public ICollection<FuelEntry> FuelEntries { get; private set; } = [];
    public ICollection<ServiceHistory> ServiceHistories { get; private set; } = [];
    public ICollection<VehicleDocument> VehicleDocuments { get; private set; } = [];
    public ICollection<VehicleLoan> VehicleLoans { get; private set; } = [];
    public ICollection<VehicleBreakdown> VehicleBreakdowns { get; private set; } = [];
    public ICollection<DriverAssignment> DriverAssignments { get; private set; } = [];
    public ICollection<VehicleOdometerHistory> OdometerHistories { get; private set; } = [];
    public ICollection<FuelAnalytics> FuelAnalytics { get; set; } = [];
    public ICollection<ExpenseForecast> ExpenseForecasts { get; set; } = [];
    public ICollection<MaintenancePrediction> MaintenancePredictions { get; set; } = [];

    private Vehicle()
    {
    }

    public Vehicle(VehicleDetails details, string? createdBy = "System")
    {
        ApplyDetails(details);
        Id = Guid.NewGuid();
        VehicleStatus = VehicleStatusEnum.Available;
        SetCreated(createdBy);
    }

    public void Update(VehicleDetails details, string? updatedBy = "System")
    {
        ApplyDetails(details);
        SetUpdated(updatedBy);
    }

    public void ChangeStatus(VehicleStatusEnum status, string? updatedBy = "System")
    {
        VehicleStatus = status;
        SetUpdated(updatedBy);
    }

    private void ApplyDetails(VehicleDetails details)
    {
        if (string.IsNullOrWhiteSpace(details.VehicleNumber))
            throw new ArgumentException("Vehicle number is required.");
        if (!Enum.IsDefined(details.VehicleType) || !Enum.IsDefined(details.OwnershipType))
            throw new ArgumentException("Choose a valid vehicle type and ownership type.");
        if (details.VehicleType == VehicleTypeEnum.Truck && string.IsNullOrWhiteSpace(details.RegistrationNumber))
            throw new ArgumentException("Registration number is required for trucks.");
        if (details.CapacityTon is <= 0 || (details.VehicleType == VehicleTypeEnum.Truck && details.CapacityTon is null))
            throw new ArgumentException("Enter a positive payload capacity for trucks and whenever capacity is supplied.");
        if (details.SeatCapacity is <= 0)
            throw new ArgumentException("Seat capacity must be greater than zero.");
        if (details.ManufacturingYear < 1990 || details.ManufacturingYear > DateTime.UtcNow.Year + 1)
            throw new ArgumentException("Invalid manufacturing year.");
        if (details.FuelType.HasValue && !Enum.IsDefined(details.FuelType.Value))
            throw new ArgumentException("Choose a valid fuel type.");
        if (details.VehicleCategory.HasValue && !Enum.IsDefined(details.VehicleCategory.Value))
            throw new ArgumentException("Choose a valid vehicle category.");

        VehicleType = details.VehicleType;
        VehicleTypeId = (int)details.VehicleType;
        OwnershipType = details.OwnershipType;
        VehicleNumber = details.VehicleNumber;
        RegistrationNumber = details.RegistrationNumber;
        ChassisNumber = details.ChassisNumber;
        EngineNumber = details.EngineNumber;
        Manufacturer = details.Manufacturer;
        Model = details.Model;
        ManufacturingYear = details.ManufacturingYear;
        FuelType = details.FuelType;
        VehicleCategory = details.VehicleCategory;
        CapacityTon = details.CapacityTon;
        SeatCapacity = details.SeatCapacity;
        PurchaseDate = details.PurchaseDate;
        PurchasePrice = details.PurchasePrice;
    }
}
