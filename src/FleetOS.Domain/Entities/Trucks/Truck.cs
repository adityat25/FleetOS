using FleetOS.Domain.Common;
using FleetOS.Domain.Entities.Analytics;
using FleetOS.Domain.Entities.Trips;
using FleetOS.Domain.Enums;

namespace FleetOS.Domain.Entities.Trucks;

public sealed class Truck : BaseEntity<Guid>
{
    public TruckOwnershipTypeEnum OwnershipType { get; private set; }

    public string TruckNumber { get; private set; } = null!;

    public string RegistrationNumber { get; private set; } = null!;

    public string ChassisNumber { get; private set; } = null!;

    public string EngineNumber { get; private set; } = null!;

    public string Model { get; private set; } = null!;

    public string Manufacturer { get; private set; } = null!;

    public int ManufacturingYear { get; private set; }

    public FuelTypeEnum FuelType { get; private set; }

    public TruckCategoryEnum TruckCategory { get; private set; }

    public decimal CapacityTon { get; private set; }

    public DateOnly? PurchaseDate { get; private set; }

    public decimal PurchasePrice { get; private set; }

    public long CurrentOdometer { get; private set; }

    public TruckStatusEnum TruckStatus { get; private set; }

    public ICollection<Trip> Trips { get; private set; } = [];

    public ICollection<FuelEntry> FuelEntries { get; private set; } = [];

    public ICollection<ServiceHistory> ServiceHistories { get; private set; } = [];

    public ICollection<TruckDocument> TruckDocuments { get; private set; } = [];

    public ICollection<TruckLoan> TruckLoans { get; private set; } = [];

    public ICollection<TruckBreakdown> TruckBreakdowns { get; private set; } = [];

    public ICollection<DriverAssignment> DriverAssignments { get; private set; } = [];

    public ICollection<TruckOdometerHistory> OdometerHistories { get; private set; } = [];
    public ICollection<FuelAnalytics>
    FuelAnalytics
    { get; set; }
    = new List<FuelAnalytics>();

    public ICollection<ExpenseForecast>
        ExpenseForecasts
    { get; set; }
        = new List<ExpenseForecast>();

    public ICollection<MaintenancePrediction>
        MaintenancePredictions
    { get; set; }
        = new List<MaintenancePrediction>();

    private Truck()
    {
    }

    public Truck(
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

        Id = Guid.NewGuid();

        OwnershipType = ownershipType;
        TruckNumber = truckNumber;
        RegistrationNumber = registrationNumber;
        ChassisNumber = chassisNumber;
        EngineNumber = engineNumber;
        Manufacturer = manufacturer;
        Model = model;
        ManufacturingYear = manufacturingYear;
        FuelType = fuelType;
        TruckCategory = truckCategory;
        CapacityTon = capacityTon;
        PurchaseDate = purchaseDate;
        PurchasePrice = purchasePrice;

        TruckStatus = TruckStatusEnum.Available;
        CurrentOdometer = 0;

        SetCreated(createdBy);
    }

    public void Update(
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
        string? updatedBy = "System")
    {
        OwnershipType = ownershipType;
        TruckNumber = truckNumber;
        RegistrationNumber = registrationNumber;
        ChassisNumber = chassisNumber;
        EngineNumber = engineNumber;
        Manufacturer = manufacturer;
        Model = model;
        ManufacturingYear = manufacturingYear;
        FuelType = fuelType;
        TruckCategory = truckCategory;
        CapacityTon = capacityTon;
        PurchaseDate = purchaseDate;
        PurchasePrice = purchasePrice;

        SetUpdated(updatedBy);
    }
    public void ChangeStatus(
    TruckStatusEnum status,
    string? updatedBy = "System")
    {
        TruckStatus = status;

        SetUpdated(updatedBy);
    }
}