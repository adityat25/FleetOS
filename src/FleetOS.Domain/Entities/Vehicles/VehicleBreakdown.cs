using FleetOS.Domain.Common;
using FleetOS.Domain.Entities.Trips;
using FleetOS.Domain.Enums;

namespace FleetOS.Domain.Entities.Vehicles;

public sealed class VehicleBreakdown
    : BaseEntity<Guid>
{
    public Guid VehicleId
    {
        get;
        private set;
    }

    public Guid? TripId
    {
        get;
        private set;
    }

    public BreakdownTypeEnum BreakdownType
    {
        get;
        private set;
    }

    public DateTime BreakdownDate
    {
        get;
        private set;
    }

    public string? Location
    {
        get;
        private set;
    }

    public string? Reason
    {
        get;
        private set;
    }

    public decimal RepairCost
    {
        get;
        private set;
    }

    public decimal DowntimeHours
    {
        get;
        private set;
    }

    public string? Remarks
    {
        get;
        private set;
    }

    public Vehicle Vehicle
    {
        get;
        private set;
    } = null!;

    public Trip? Trip
    {
        get;
        private set;
    }

    private VehicleBreakdown()
    {
    }

    public VehicleBreakdown(
        Guid vehicleId,
        Guid? tripId,
        BreakdownTypeEnum breakdownType,
        DateTime breakdownDate,
        string? location,
        string? reason,
        decimal repairCost,
        decimal downtimeHours,
        string? remarks,
        string? createdBy)
    {
        if (vehicleId == Guid.Empty)
        {
            throw new ArgumentException(
                "Vehicle is required.");
        }

        if (repairCost < 0)
        {
            throw new ArgumentException(
                "Repair cost cannot be negative.");
        }

        if (downtimeHours < 0)
        {
            throw new ArgumentException(
                "Downtime hours cannot be negative.");
        }

        Id = Guid.NewGuid();

        VehicleId = vehicleId;
        TripId = tripId;
        BreakdownType = breakdownType;
        BreakdownDate = breakdownDate;
        Location = location;
        Reason = reason;
        RepairCost = repairCost;
        DowntimeHours = downtimeHours;
        Remarks = remarks;

        SetCreated(createdBy);
    }

    public void Update(
        Guid? tripId,
        BreakdownTypeEnum breakdownType,
        DateTime breakdownDate,
        string? location,
        string? reason,
        decimal repairCost,
        decimal downtimeHours,
        string? remarks,
        string? modifiedBy)
    {
        if (repairCost < 0)
        {
            throw new ArgumentException(
                "Repair cost cannot be negative.");
        }

        if (downtimeHours < 0)
        {
            throw new ArgumentException(
                "Downtime hours cannot be negative.");
        }

        TripId = tripId;
        BreakdownType = breakdownType;
        BreakdownDate = breakdownDate;
        Location = location;
        Reason = reason;
        RepairCost = repairCost;
        DowntimeHours = downtimeHours;
        Remarks = remarks;

        SetUpdated(modifiedBy);
        
    }
}