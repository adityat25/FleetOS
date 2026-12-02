using System.Data;
using FleetOS.Application.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Authentication;

public sealed record StaffRole(Guid Id, string Name);

public sealed record StaffAccount
{
    public Guid Id { get; init; }
    public required string Email { get; init; }
    public Guid RoleId { get; init; }
    public required string Role { get; init; }
    public bool IsEnabled { get; init; }
    public bool EmailConfirmed { get; init; }
}

public sealed class StaffAccounts(
    FleetIdentityDbContext db,
    UserManager<StaffUser> users,
    RoleManager<IdentityRole<Guid>> roles)
{
    public static readonly Guid DevelopmentAdminId = new("cbca3bb9-65aa-4b02-8d83-50e2be9e4ada");

    public Task<List<StaffRole>> ListRolesAsync(bool canManageSuperAdmins, CancellationToken cancellationToken) =>
        db.Roles.Where(role => canManageSuperAdmins || role.Name != FleetRoles.SuperAdmin).OrderBy(role => role.Name)
            .Select(role => new StaffRole(role.Id, role.Name!))
            .ToListAsync(cancellationToken);

    public Task<List<StaffAccount>> ListAsync(CancellationToken cancellationToken) =>
        Accounts.OrderBy(account => account.Email).ToListAsync(cancellationToken);

    public Task<StaffAccount?> FindAsync(Guid userId, CancellationToken cancellationToken) =>
        Accounts.SingleOrDefaultAsync(account => account.Id == userId, cancellationToken);

    private IQueryable<StaffAccount> Accounts =>
        from user in db.Users
        join assignment in db.UserRoles on user.Id equals assignment.UserId
        join role in db.Roles on assignment.RoleId equals role.Id
        select new StaffAccount
        {
            Id = user.Id,
            Email = user.Email!,
            RoleId = role.Id,
            Role = role.Name!,
            IsEnabled = user.IsEnabled,
            EmailConfirmed = user.EmailConfirmed
        };

    public async Task<(IdentityResult Result, Guid UserId, string? Token)> InviteAsync(
        string email, Guid roleId, bool canManageSuperAdmins, CancellationToken cancellationToken)
    {
        var role = await roles.FindByIdAsync(roleId.ToString());
        if (role is null)
            return (Failure("UnknownRole", "Choose an existing FleetOS role."), Guid.Empty, null);
        if (role.Name == FleetRoles.SuperAdmin && !canManageSuperAdmins)
            return (ProtectedAccount(), Guid.Empty, null);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var user = NewUser(email, confirmed: false);
        var result = await users.CreateAsync(user);
        if (result.Succeeded)
            result = await users.AddToRoleAsync(user, role.Name!);
        if (!result.Succeeded)
            return (result, Guid.Empty, null);

        var token = await users.GeneratePasswordResetTokenAsync(user);
        await transaction.CommitAsync(cancellationToken);
        return (result, user.Id, token);
    }

    public async Task<(IdentityResult Result, string? Token)> IssuePasswordSetupAsync(
        Guid userId, bool canManageSuperAdmins, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null)
            return (Failure("UnknownUser", "Staff account not found."), null);
        if (!canManageSuperAdmins && await users.IsInRoleAsync(user, FleetRoles.SuperAdmin))
            return (ProtectedAccount(), null);
        if (!user.IsEnabled)
            return (Failure("DisabledUser", "Enable the staff account before issuing a setup token."), null);

        var result = await users.UpdateSecurityStampAsync(user);
        if (!result.Succeeded)
            return (result, null);

        var token = await users.GeneratePasswordResetTokenAsync(user);
        await transaction.CommitAsync(cancellationToken);
        return (result, token);
    }

    public async Task<IdentityResult> SetPasswordAsync(Guid userId, string token, string password)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null || !user.IsEnabled)
            return Failure("InvalidToken", "The setup token is invalid or expired.");

        user.EmailConfirmed = true;
        user.AccessFailedCount = 0;
        user.LockoutEnd = null;
        return await users.ResetPasswordAsync(user, token, password);
    }

    public async Task<IdentityResult> UpdateAsync(
        Guid userId, Guid roleId, bool enabled, bool canManageSuperAdmins, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null)
            return Failure("UnknownUser", "Staff account not found.");

        var role = await roles.FindByIdAsync(roleId.ToString());
        if (role is null)
            return Failure("UnknownRole", "Choose an existing FleetOS role.");

        var currentRole = (await users.GetRolesAsync(user)).SingleOrDefault();
        if (!canManageSuperAdmins && (currentRole == FleetRoles.SuperAdmin || role.Name == FleetRoles.SuperAdmin))
            return ProtectedAccount();

        if (currentRole == FleetRoles.SuperAdmin && user.IsEnabled && (!enabled || role.Name != FleetRoles.SuperAdmin) &&
            !await Accounts.AnyAsync(account => account.Id != user.Id && account.Role == FleetRoles.SuperAdmin &&
                account.IsEnabled && account.EmailConfirmed, cancellationToken))
        {
            return Failure("LastSuperAdmin", "FleetOS must have at least one enabled Super Admin.");
        }

        if (currentRole == FleetRoles.Admin && user.IsEnabled && (!enabled || role.Name != FleetRoles.Admin) &&
            !await Accounts.AnyAsync(account =>
                account.Id != user.Id && (account.Role == FleetRoles.Admin || account.Role == FleetRoles.SuperAdmin) &&
                account.IsEnabled && account.EmailConfirmed, cancellationToken))
        {
            return Failure("LastAdmin", "FleetOS must have at least one enabled administrator.");
        }

        if (currentRole == role.Name && user.IsEnabled == enabled)
            return IdentityResult.Success;

        if (currentRole != role.Name)
        {
            if (currentRole is not null)
            {
                var removed = await users.RemoveFromRoleAsync(user, currentRole);
                if (!removed.Succeeded)
                    return removed;
            }

            var added = await users.AddToRoleAsync(user, role.Name!);
            if (!added.Succeeded)
                return added;
        }

        user.IsEnabled = enabled;
        var result = await users.UpdateSecurityStampAsync(user);
        if (result.Succeeded)
            await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public Task<IdentityResult> BootstrapAdminAsync(string email, string password, CancellationToken cancellationToken) =>
        BootstrapAsync(email, password, FleetRoles.Admin, cancellationToken);

    public Task<IdentityResult> BootstrapSuperAdminAsync(string email, string password, CancellationToken cancellationToken) =>
        BootstrapAsync(email, password, FleetRoles.SuperAdmin, cancellationToken);

    private async Task<IdentityResult> BootstrapAsync(
        string email, string password, string role, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        if (await Accounts.AnyAsync(account => account.Role == role, cancellationToken))
            return Failure("AdminExists", $"An account with the {role} role already exists.");

        var user = NewUser(email, confirmed: true);
        var result = await users.CreateAsync(user, password);
        if (result.Succeeded)
            result = await users.AddToRoleAsync(user, role);
        if (result.Succeeded)
            await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public async Task<IdentityResult> SeedDevelopmentAdminAsync(CancellationToken cancellationToken)
    {
        const string username = "admin";
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var existing = await users.FindByNameAsync(username);
        if (existing is not null)
        {
            if (existing.Id == DevelopmentAdminId && existing.IsEnabled && await users.IsInRoleAsync(existing, FleetRoles.Admin))
                return IdentityResult.Success;

            return Failure("DevelopmentAdminUnavailable", "The username 'admin' already belongs to an account that cannot be seeded.");
        }

        var user = NewUser("admin@fleetos.local", confirmed: true);
        user.Id = DevelopmentAdminId;
        user.UserName = username;
        user.PasswordHash = users.PasswordHasher.HashPassword(user, "password");
        var result = await users.CreateAsync(user);
        if (result.Succeeded)
            result = await users.AddToRoleAsync(user, FleetRoles.Admin);
        if (result.Succeeded)
            await transaction.CommitAsync(cancellationToken);
        return result;
    }

    private static StaffUser NewUser(string email, bool confirmed) => new()
    {
        Id = Guid.NewGuid(),
        Email = email,
        UserName = email,
        EmailConfirmed = confirmed
    };

    private static IdentityResult Failure(string code, string description) =>
        IdentityResult.Failed(new IdentityError { Code = code, Description = description });

    private static IdentityResult ProtectedAccount() => Failure("ProtectedAccount", "Only a Super Admin can manage Super Admin accounts.");
}
