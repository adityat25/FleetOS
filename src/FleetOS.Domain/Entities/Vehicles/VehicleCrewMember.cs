using FleetOS.Domain.Common;
using FleetOS.Domain.Enums;

namespace FleetOS.Domain.Entities.Vehicles;

public sealed class VehicleCrewMember : BaseEntity<Guid>
{
    public const int NameMaxLength = 150;

    public string Name { get; private set; } = null!;
    public VehicleCrewRole? DefaultRole { get; private set; }

    private VehicleCrewMember() { }

    public VehicleCrewMember(string name, VehicleCrewRole defaultRole, string actor)
    {
        SetProfile(name, defaultRole);
        Id = Guid.NewGuid();
        SetCreated(actor);
    }

    public void UpdateProfile(string name, VehicleCrewRole defaultRole, string actor)
    {
        SetProfile(name, defaultRole);
        SetUpdated(actor);
    }

    public static bool IsCrewRole(VehicleCrewRole role) => role is VehicleCrewRole.Conductor or VehicleCrewRole.Cleaner;

    public static bool IsValidProfile(string? name, VehicleCrewRole role) =>
        name?.Trim().Length is > 0 and <= NameMaxLength && IsCrewRole(role);

    private void SetProfile(string name, VehicleCrewRole role)
    {
        if (!IsValidProfile(name, role))
            throw new ArgumentException("Enter a name and choose Conductor or Cleaner.");

        Name = name.Trim();
        DefaultRole = role;
    }
}
