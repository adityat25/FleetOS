using Microsoft.AspNetCore.Identity;

namespace FleetOS.Infrastructure.Authentication;

public sealed class StaffUser : IdentityUser<Guid>
{
    public bool IsEnabled { get; set; } = true;
}
