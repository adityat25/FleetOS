using FleetOS.Domain.Common;
using FleetOS.Domain.Enums;

namespace FleetOS.Domain.Entities.Vehicles;

public sealed class VehicleMaintenanceOverride : BaseEntity<Guid>
{
    public Guid VehicleId { get; private set; }
    public ServiceTypeEnum ServiceType { get; private set; }
    public int? IntervalKm { get; private set; }
    public int? IntervalMonths { get; private set; }
    public string Reason { get; private set; } = null!;

    private VehicleMaintenanceOverride() { }

    public VehicleMaintenanceOverride(Guid vehicleId, ServiceTypeEnum serviceType, string actor)
    {
        Id = Guid.NewGuid();
        VehicleId = vehicleId;
        ServiceType = serviceType;
        SetCreated(actor);
    }

    public void SetIntervals(int? km, int? months, string reason, string actor)
    {
        IntervalKm = km;
        IntervalMonths = months;
        Reason = reason;
        SetUpdated(actor);
    }
}
