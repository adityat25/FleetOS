using FleetOS.Domain.Common;
using FleetOS.Domain.Enums;

namespace FleetOS.Domain.Entities.Vehicles;

public sealed class VehicleCrewPayRate : BaseEntity<Guid>
{
    public const decimal MaximumAmount = 999_999_999.99m;

    public Guid CrewMemberId { get; private set; }
    public DateOnly EffectiveFrom { get; private set; }
    public VehicleCrewPayBasis PayBasis { get; private set; }
    public decimal Amount { get; private set; }

    private VehicleCrewPayRate() { }

    public VehicleCrewPayRate(Guid crewMemberId, DateOnly effectiveFrom, VehicleCrewPayBasis payBasis, decimal amount, string actor)
    {
        if (crewMemberId == Guid.Empty || !IsValid(effectiveFrom, payBasis, amount))
            throw new ArgumentException("Enter a valid crew pay amount, basis, and effective date.");

        Id = Guid.NewGuid();
        CrewMemberId = crewMemberId;
        EffectiveFrom = effectiveFrom;
        PayBasis = payBasis;
        Amount = amount;
        SetCreated(actor);
    }

    public static bool IsValid(DateOnly effectiveFrom, VehicleCrewPayBasis payBasis, decimal amount) =>
        effectiveFrom >= new DateOnly(1990, 1, 1) && Enum.IsDefined(payBasis) &&
        amount is >= 0 and <= MaximumAmount && decimal.Round(amount, 2) == amount;
}
