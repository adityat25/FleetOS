using FleetOS.Domain.Entities.Vehicles;
using FleetOS.Domain.Enums;

namespace FleetOS.Domain.Entities.Trips;

public sealed class TripVehicleAttachment
{
    public Guid TripId { get; private set; }
    public Guid VehicleId { get; private set; }
    public string VehicleNumber { get; private set; } = null!;
    public VehicleTypeEnum VehicleType { get; private set; }

    private TripVehicleAttachment()
    {
    }

    internal TripVehicleAttachment(Guid tripId, Vehicle vehicle)
    {
        TripId = tripId;
        VehicleId = vehicle.Id;
        VehicleNumber = vehicle.VehicleNumber;
        VehicleType = vehicle.VehicleType;
    }
}
