using FleetOS.Domain.Common;
using FleetOS.Domain.Enums;

namespace FleetOS.Domain.Entities.Vehicles;

public sealed class VehicleCrewAssignment : BaseEntity<Guid>
{
    public Guid VehicleId { get; private set; }
    public Guid CrewMemberId { get; private set; }
    public VehicleCrewMember CrewMember { get; private set; } = null!;
    public VehicleCrewRole Role { get; private set; }
    public DateOnly AssignedOn { get; private set; }
    public DateOnly? ReleasedOn { get; private set; }

    private VehicleCrewAssignment() { }

    public VehicleCrewAssignment(Guid vehicleId, Guid crewMemberId, VehicleCrewRole role, DateOnly assignedOn, string actor)
    {
        if (role is not (VehicleCrewRole.Conductor or VehicleCrewRole.Cleaner))
            throw new ArgumentException("Choose Conductor or Cleaner.", nameof(role));

        Id = Guid.NewGuid();
        VehicleId = vehicleId;
        CrewMemberId = crewMemberId;
        Role = role;
        AssignedOn = assignedOn;
        SetCreated(actor);
    }

    public void Release(DateOnly releasedOn, string actor)
    {
        if (ReleasedOn.HasValue)
            throw new InvalidOperationException("This assignment has already been released.");
        if (releasedOn < AssignedOn)
            throw new ArgumentException("The release date must be on or after the assignment date.", nameof(releasedOn));

        ReleasedOn = releasedOn;
        SetUpdated(actor);
    }
}
