using FleetOS.Domain.Common;
using FleetOS.Domain.Entities.Drivers;

namespace FleetOS.Domain.Entities.Trucks;

public sealed class DriverAssignment : BaseEntity<Guid>
{
    public Guid DriverId { get; private set; }

    public Guid TruckId { get; private set; }

    public DateTime AssignedDate { get; private set; }

    public DateTime? ReleasedDate { get; private set; }

    public bool IsCurrent { get; private set; }

    public string? Remarks { get; private set; }

    public Driver Driver { get; private set; } = null!;

    public Truck Truck { get; private set; } = null!;

    private DriverAssignment()
    {
    }

    public DriverAssignment(
        Guid driverId,
        Guid truckId,
        DateTime assignedDate,
        string? remarks,
        string? createdBy = "System")
    {
        if (driverId == Guid.Empty)
        {
            throw new ArgumentException(
                "Driver is required.",
                nameof(driverId));
        }

        if (truckId == Guid.Empty)
        {
            throw new ArgumentException(
                "Truck is required.",
                nameof(truckId));
        }

        if (assignedDate > DateTime.UtcNow.AddDays(1))
        {
            throw new ArgumentException(
                "Assigned date cannot be in the future.",
                nameof(assignedDate));
        }

        Id = Guid.NewGuid();

        DriverId = driverId;
        TruckId = truckId;

        AssignedDate = assignedDate;

        ReleasedDate = null;

        IsCurrent = true;

        Remarks = remarks;

        SetCreated(createdBy);
    }

    public void Release(
        DateTime releasedDate,
        string? remarks = null,
        string? updatedBy = "System")
    {
        ReleasedDate = releasedDate;

        IsCurrent = false;

        Remarks = remarks;

        SetUpdated(updatedBy);
    }

    public void UpdateRemarks(
        string? remarks,
        string? updatedBy = "System")
    {
        Remarks = remarks;

        SetUpdated(updatedBy);
    }

}