using FleetOS.Domain.Common;
using FleetOS.Domain.Entities.Billings;
using FleetOS.Domain.Entities.Customers;
using FleetOS.Domain.Entities.Drivers;
using FleetOS.Domain.Entities.Shared;
using FleetOS.Domain.Entities.Vehicles;
using FleetOS.Domain.Enums;

namespace FleetOS.Domain.Entities.Trips;

public sealed class Trip : BaseEntity<Guid>
{
    public string TripNumber { get; private set; } = null!;

    public Guid CustomerId { get; private set; }

    public Guid VehicleId { get; private set; }

    public Guid DriverId { get; private set; }

    public Guid? RouteId { get; private set; }

    public Guid? StartOdometerHistoryId { get; private set; }

    public Guid? EndOdometerHistoryId { get; private set; }

    public string SourceLocation { get; private set; } = null!;

    public string DestinationLocation { get; private set; } = null!;

    public TripStatusEnum TripStatus { get; private set; }

    public TripTypeEnum TripType { get; private set; }

    public string? TripReferenceNo { get; private set; }

    public DateTime BookingDate { get; private set; }

    public DateTime? PlannedStartDate { get; private set; }

    public DateTime? ActualStartDate { get; private set; }

    public DateTime? PlannedEndDate { get; private set; }

    public DateTime? ActualEndDate { get; private set; }

    public string? MaterialName { get; private set; }

    public decimal? LoadWeight { get; private set; }

    public WeightUnitEnum? WeightUnit { get; private set; }

    public decimal PlannedDistanceKm { get; private set; }

    public decimal ActualDistanceKm { get; private set; }

    public decimal ExpectedFuelLiters { get; private set; }

    public decimal? ActualFuelLiters { get; private set; }

    public decimal ExpectedTravelHours { get; private set; }

    public decimal ActualTravelHours { get; private set; }

    public decimal ExpectedTollAmount { get; private set; }

    public decimal ActualTollAmount { get; private set; }

    public decimal FreightAmount { get; private set; }

    public decimal AdvanceAmount { get; private set; }

    public decimal BalanceAmount { get; private set; }

    public string? Remarks { get; private set; }

    public Customer Customer { get; private set; } = null!;
    public Driver Driver { get; private set; } = null!;
    public Vehicle Vehicle { get; private set; } = null!;

    private readonly List<TripVehicleAttachment> _vehicleAttachments = [];

    public IReadOnlyCollection<TripVehicleAttachment> VehicleAttachments => _vehicleAttachments;

    public void SetVehicleAttachments(IReadOnlyCollection<Vehicle> vehicles)
    {
        var ids = vehicles.Select(vehicle => vehicle.Id).ToHashSet();
        _vehicleAttachments.RemoveAll(attachment => !ids.Contains(attachment.VehicleId));
        var retained = _vehicleAttachments.Select(attachment => attachment.VehicleId).ToHashSet();
        foreach (var vehicle in vehicles.Where(vehicle => retained.Add(vehicle.Id)))
            _vehicleAttachments.Add(new TripVehicleAttachment(Id, vehicle));
    }
    public Route? Route { get; private set; }

    public VehicleOdometerHistory?
        StartOdometerHistory
    {
        get;
        private set;
    }

    public VehicleOdometerHistory?
        EndOdometerHistory
    {
        get;
        private set;
    }

    public ICollection<FuelEntry>
        FuelEntries
    {
        get;
        private set;
    } = [];

    public ICollection<TripExpense>
        TripExpenses
    {
        get;
        private set;
    } = [];

    public ICollection<TripStatusHistory>
        StatusHistories
    {
        get;
        private set;
    } = [];

    public ICollection<VehicleBreakdown>
        VehicleBreakdowns
    {
        get;
        private set;
    } = [];

    public Invoice? Invoice
    {
        get;
        private set;
    }

    public decimal TotalExpense =>
        TripExpenses.Sum(
            x => x.Amount);

    public decimal NetProfit =>
        FreightAmount -
        TotalExpense;

    public decimal ProfitMargin =>
        FreightAmount == 0
            ? 0
            : (NetProfit /
               FreightAmount) * 100;

    private Trip()
    {
    }

    public Trip(
        string tripNumber,
        Guid customerId,
        Guid vehicleId,
        Guid driverId,
        Guid? routeId,
        string sourceLocation,
        string destinationLocation,
        DateTime bookingDate,
        decimal freightAmount,
        decimal? loadWeight,
        WeightUnitEnum? weightUnit,
        TripTypeEnum tripType,
        string? createdBy = "System",
        string? remarks = null)
    {
        if (string.IsNullOrWhiteSpace(
                tripNumber))
            throw new ArgumentException(
                "Trip number is required.");

        if (customerId == Guid.Empty)
            throw new ArgumentException(
                "Customer is required.");

        if (vehicleId == Guid.Empty)
            throw new ArgumentException(
                "Vehicle is required.");

        if (driverId == Guid.Empty)
            throw new ArgumentException(
                "Driver is required.");

        if (string.IsNullOrWhiteSpace(
                sourceLocation))
            throw new ArgumentException(
                "Source location is required.");

        if (string.IsNullOrWhiteSpace(
                destinationLocation))
            throw new ArgumentException(
                "Destination location is required.");

        if (freightAmount < 0)
            throw new ArgumentException(
                "Invalid freight amount.");

        if (loadWeight < 0)
            throw new ArgumentException(
                "Invalid load weight.");

        Id = Guid.NewGuid();

        TripNumber = tripNumber;

        CustomerId = customerId;

        VehicleId = vehicleId;

        DriverId = driverId;

        RouteId = routeId;

        SourceLocation = sourceLocation;

        DestinationLocation =
            destinationLocation;

        BookingDate = bookingDate;

        FreightAmount =
            freightAmount;

        BalanceAmount =
            freightAmount;

        LoadWeight =
            loadWeight;

        WeightUnit =
            weightUnit;

        TripType =
            tripType;

        Remarks = remarks;

        TripStatus =
            TripStatusEnum.Planned;

        SetCreated(createdBy);
    }

    public void Update(
        Guid customerId,
        Guid vehicleId,
        Guid driverId,
        Guid? routeId,
        string sourceLocation,
        string destinationLocation,
        decimal freightAmount,
        decimal? loadWeight,
        WeightUnitEnum? weightUnit,
        TripTypeEnum tripType,
        string? remarks,
        string? updatedBy = "System")
    {
        CustomerId = customerId;

        VehicleId = vehicleId;

        DriverId = driverId;

        RouteId = routeId;

        SourceLocation =
            sourceLocation;

        DestinationLocation =
            destinationLocation;

        FreightAmount =
            freightAmount;

        BalanceAmount =
            freightAmount -
            AdvanceAmount;

        LoadWeight =
            loadWeight;

        WeightUnit =
            weightUnit;

        TripType =
            tripType;

        Remarks = remarks;

        SetUpdated(updatedBy);
    }

    public void StartTrip(
        Guid? startOdometerHistoryId,
        DateTime actualStartDate,
        string? updatedBy = "System")
    {
        StartOdometerHistoryId =
            startOdometerHistoryId;

        ActualStartDate =
            actualStartDate;

        TripStatus =
            TripStatusEnum.InTransit;

        SetUpdated(updatedBy);
    }

    public void CompleteTrip(
        Guid? endOdometerHistoryId,
        DateTime actualEndDate,
        decimal actualDistanceKm,
        decimal? actualFuelLiters,
        decimal actualTravelHours,
        decimal actualTollAmount,
        string? updatedBy = "System")
    {
        EndOdometerHistoryId =
            endOdometerHistoryId;

        ActualEndDate =
            actualEndDate;

        ActualDistanceKm =
            actualDistanceKm;

        ActualFuelLiters =
            actualFuelLiters;

        ActualTravelHours =
            actualTravelHours;

        ActualTollAmount =
            actualTollAmount;

        TripStatus =
            TripStatusEnum.Completed;

        SetUpdated(updatedBy);
    }

    public void Cancel(
        string? remarks,
        string? updatedBy = "System")
    {
        Remarks = remarks;

        TripStatus =
            TripStatusEnum.Cancelled;

        SetUpdated(updatedBy);
    }

    public void AddAdvance(
        decimal amount,
        string? updatedBy = "System")
    {
        AdvanceAmount += amount;

        BalanceAmount =
            FreightAmount -
            AdvanceAmount;

        SetUpdated(updatedBy);
    }
}
