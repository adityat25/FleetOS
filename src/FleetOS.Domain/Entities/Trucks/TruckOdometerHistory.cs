using FleetOS.Domain.Common;
using FleetOS.Domain.Entities.Trips;
using FleetOS.Domain.Enums;

namespace FleetOS.Domain.Entities.Trucks;

public sealed class TruckOdometerHistory : BaseEntity<Guid>
{
    public Guid TruckId { get; private set; }

    public DateTime ReadingDate { get; private set; }

    public long OdometerReading { get; private set; }

    public OdometerSourceTypeEnum SourceType { get; private set; }

    public string? Remarks { get; private set; }

    public Truck Truck { get; private set; } = null!;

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

    private TruckOdometerHistory() { }

    public TruckOdometerHistory(
        Guid truckId,
        DateTime readingDate,
        long odometerReading,
        OdometerSourceTypeEnum sourceType,
        string? remarks,
        string? createdBy)
    {
        if (truckId == Guid.Empty)
        {
            throw new ArgumentException(
                "Truck is required.");
        }

        if (odometerReading <= 0)
        {
            throw new ArgumentException(
                "Invalid odometer reading.");
        }

        Id = Guid.NewGuid();

        TruckId = truckId;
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