using FleetOS.Domain.Common;
using FleetOS.Domain.Enums;

namespace FleetOS.Domain.Entities.Trips;

public sealed class TripCrewMember : BaseEntity<Guid>
{
    public Guid TripId { get; private set; }
    public Guid CrewMemberId { get; private set; }
    public string Name { get; private set; } = null!;
    public VehicleCrewRole Role { get; private set; }
    public decimal? PerTripPay { get; private set; }

    private TripCrewMember() { }

    public TripCrewMember(Guid tripId, Guid crewMemberId, string name, VehicleCrewRole role, decimal? perTripPay)
    {
        Id = Guid.NewGuid();
        TripId = tripId;
        CrewMemberId = crewMemberId;
        Name = name;
        Role = role;
        PerTripPay = perTripPay;
        SetCreated();
    }
}
