using FleetOS.Application.Authentication;

namespace FleetOS.Infrastructure.Authentication;

public sealed class StaffRoleAccess
{
    public Guid RoleId { get; init; }
    public RoleGrants Grants { get; set; }
    public byte[] Version { get; private set; } = [];
}
