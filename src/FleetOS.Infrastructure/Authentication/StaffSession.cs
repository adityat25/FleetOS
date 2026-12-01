namespace FleetOS.Infrastructure.Authentication;

public sealed class StaffSession
{
    public Guid Id { get; init; }
    public Guid StaffUserId { get; init; }
    public StaffUser StaffUser { get; init; } = null!;
    public required string SecurityStamp { get; init; }
    public required string RefreshTokenHash { get; init; }
    public DateTimeOffset IdleExpiresAt { get; init; }
    public DateTimeOffset AbsoluteExpiresAt { get; init; }
}
