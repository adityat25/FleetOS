using FleetOS.Domain.Common;

namespace FleetOS.Domain.Entities.Billings;

public sealed class CustomerRateAgreement : BaseEntity<Guid>
{
    public Guid CustomerId { get; private set; }
    public Guid? RouteId { get; private set; }
    public int VehicleTypeId { get; private set; }
    public DateOnly EffectiveFrom { get; private set; }
    public DateOnly? EffectiveUntil { get; private set; }
    public decimal Rate { get; private set; }
    public string Currency { get; private set; } = "INR";
    public string SourceReference { get; private set; } = null!;
    public int Version { get; private set; }

    private CustomerRateAgreement() { }

    public CustomerRateAgreement(Guid customerId, Guid? routeId, int vehicleTypeId, DateOnly effectiveFrom,
        DateOnly? effectiveUntil, decimal rate, string sourceReference, int version, string actor)
    {
        Id = Guid.NewGuid();
        CustomerId = customerId;
        RouteId = routeId;
        VehicleTypeId = vehicleTypeId;
        EffectiveFrom = effectiveFrom;
        EffectiveUntil = effectiveUntil;
        Rate = rate;
        SourceReference = sourceReference;
        Version = version;
        SetCreated(actor);
    }
}
