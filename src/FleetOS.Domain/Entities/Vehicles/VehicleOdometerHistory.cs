using FleetOS.Domain.Common;
using FleetOS.Domain.Entities.Trips;
using FleetOS.Domain.Enums;

namespace FleetOS.Domain.Entities.Vehicles;

public sealed class VehicleOdometerHistory : BaseEntity<Guid>
{
    public Guid VehicleId { get; private set; }

    public DateTime ReadingDate { get; private set; }

    public long OdometerReading { get; private set; }

    public OdometerSourceTypeEnum SourceType { get; private set; }

    public string? Remarks { get; private set; }

    public Vehicle Vehicle { get; private set; } = null!;

    public ICollection<ServiceHistory> ServiceHistories
    {
        get;
        private set;
    } = [];

    public ICollection<FuelEntry> FuelEntries
    {
        get;
        private set;
    } = [];

    private VehicleOdometerHistory() { }

    public VehicleOdometerHistory(
        Guid vehicleId,
        DateTime readingDate,
        long odometerReading,
        OdometerSourceTypeEnum sourceType,
        string? remarks,
        string? createdBy)
    {
        if (vehicleId == Guid.Empty)
        {
            throw new ArgumentException(
                "Vehicle is required.");
        }

        if (odometerReading <= 0)
        {
            throw new ArgumentException(
                "Invalid odometer reading.");
        }

        Id = Guid.NewGuid();

        VehicleId = vehicleId;
        ReadingDate = readingDate;
        OdometerReading = odometerReading;
        SourceType = sourceType;
        Remarks = remarks;

        SetCreated(createdBy);
    }

    public void Update(
        DateTime readingDate,
        long odometerReading,
        OdometerSourceTypeEnum sourceType,
        string? remarks,
        string? updatedBy = "System")
    {
        ReadingDate = readingDate;
        OdometerReading = odometerReading;
        SourceType = sourceType;
        Remarks = remarks;

        SetUpdated(
            updatedBy);
    }
}