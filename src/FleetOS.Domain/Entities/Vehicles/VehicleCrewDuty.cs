using FleetOS.Domain.Common;

namespace FleetOS.Domain.Entities.Vehicles;

public sealed class VehicleCrewDuty : BaseEntity<Guid>
{
    public Guid CrewMemberId { get; private set; }
    public Guid VehicleId { get; private set; }
    public Guid PayRateId { get; private set; }
    public DateOnly DutyOn { get; private set; }
    public decimal Amount { get; private set; }
    public VehicleCrewMember CrewMember { get; private set; } = null!;

    private VehicleCrewDuty() { }

    public VehicleCrewDuty(Guid vehicleId, VehicleCrewPayRate rate, DateOnly dutyOn, string actor)
    {
        Id = Guid.NewGuid();
        CrewMemberId = rate.CrewMemberId;
        VehicleId = vehicleId;
        PayRateId = rate.Id;
        DutyOn = dutyOn;
        Amount = rate.Amount;
        SetCreated(actor);
    }
}
