namespace FleetOS.Domain.Entities.Vehicles;

public sealed class VehicleType
{
    public int Id { get; private set; }
    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public bool IsActive { get; private set; } = true;
}
