using System.Data;
using FleetOS.Application.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;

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
    RoleManager<IdentityRole<Guid>> roles,
    IHostEnvironment environment)
{
    public static readonly Guid DevelopmentAccountId = new("cbca3bb9-65aa-4b02-8d83-50e2be9e4ada");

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
        Guid userId, Guid? roleId, bool enabled, bool canManageSuperAdmins, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null)
            return Failure("UnknownUser", "Staff account not found.");

        var currentRole = (await users.GetRolesAsync(user)).SingleOrDefault();
        var roleName = roleId is Guid requestedRole ? (await roles.FindByIdAsync(requestedRole.ToString()))?.Name : currentRole;
        if (roleName is null)
            return Failure("UnknownRole", "Choose an existing FleetOS role.");

        var access = await CheckAccessChangeAsync(user, currentRole, roleName, enabled, canManageSuperAdmins, cancellationToken);
        if (!access.Succeeded)
            return access;
        if (currentRole == roleName && user.IsEnabled == enabled)
            return IdentityResult.Success;

        if (currentRole != roleName)
        {
            if (currentRole is not null)
            {
                var removed = await users.RemoveFromRoleAsync(user, currentRole);
                if (!removed.Succeeded)
                    return removed;
            }

            var added = await users.AddToRoleAsync(user, roleName);
            if (!added.Succeeded)
                return added;
        }

        user.IsEnabled = enabled;
        var result = await users.UpdateSecurityStampAsync(user);
        if (result.Succeeded)
            await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public async Task<IdentityResult> DeleteAsync(Guid userId, bool canManageSuperAdmins, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null)
            return Failure("UnknownUser", "Staff account not found.");

        var currentRole = (await users.GetRolesAsync(user)).SingleOrDefault();
        var access = await CheckAccessChangeAsync(user, currentRole, null, false, canManageSuperAdmins, cancellationToken);
        if (!access.Succeeded)
            return access;

        var result = await users.DeleteAsync(user);
        if (result.Succeeded)
            await transaction.CommitAsync(cancellationToken);
        return result;
    }

    private async Task<IdentityResult> CheckAccessChangeAsync(StaffUser user, string? currentRole, string? roleName,
        bool enabled, bool canManageSuperAdmins, CancellationToken cancellationToken)
    {
        if (!canManageSuperAdmins && (currentRole == FleetRoles.SuperAdmin || roleName == FleetRoles.SuperAdmin))
            return ProtectedAccount();

        var development = environment.IsDevelopment();
        var otherUsableAccounts = Accounts.Where(account => account.Id != user.Id && account.IsEnabled &&
            account.EmailConfirmed && (development || account.Id != DevelopmentAccountId));

        if (currentRole == FleetRoles.SuperAdmin && user.IsEnabled && (!enabled || roleName != FleetRoles.SuperAdmin) &&
            !await otherUsableAccounts.AnyAsync(account => account.Role == FleetRoles.SuperAdmin, cancellationToken))
            return Failure("LastSuperAdmin", "FleetOS must have at least one enabled Super Admin.");

        if (currentRole == FleetRoles.Admin && user.IsEnabled && (!enabled || roleName != FleetRoles.Admin) &&
            !await otherUsableAccounts.AnyAsync(account => account.Role == FleetRoles.Admin || account.Role == FleetRoles.SuperAdmin,
                cancellationToken))
            return Failure("LastAdmin", "FleetOS must have at least one enabled administrator.");

        return IdentityResult.Success;
    }

    public Task<IdentityResult> BootstrapAdminAsync(string email, string password, CancellationToken cancellationToken) =>
        BootstrapAsync(email, password, FleetRoles.Admin, cancellationToken);

    public Task<IdentityResult> BootstrapSuperAdminAsync(string email, string password, CancellationToken cancellationToken) =>
        BootstrapAsync(email, password, FleetRoles.SuperAdmin, cancellationToken);

    private async Task<IdentityResult> BootstrapAsync(
        string email, string password, string role, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        if (await Accounts.AnyAsync(account => account.Role == role && account.Id != DevelopmentAccountId, cancellationToken))
            return Failure("AdminExists", $"An account with the {role} role already exists.");

        var user = NewUser(email, confirmed: true);
        var result = await users.CreateAsync(user, password);
        if (result.Succeeded)
            result = await users.AddToRoleAsync(user, role);
        if (result.Succeeded)
            await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public async Task<IdentityResult> SeedDevelopmentAccountAsync(CancellationToken cancellationToken)
    {
        const string username = "test";
        if (!environment.IsDevelopment())
            return Failure("DevelopmentOnly", "The development account seed requires the Development environment.");

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var owner = await users.FindByNameAsync(username);
        if (owner is not null && owner.Id != DevelopmentAccountId)
            return Failure("DevelopmentNameTaken", "The username 'test' already belongs to another account.");

        var existing = owner ?? await users.FindByIdAsync(DevelopmentAccountId.ToString());
        if (existing is not null)
        {
            var role = (await users.GetRolesAsync(existing)).SingleOrDefault();
            if (!existing.IsEnabled || existing.UserName is not ("admin" or username) ||
                role is not (FleetRoles.Admin or FleetRoles.SuperAdmin))
                return Failure("DevelopmentAccountUnavailable", "The seeded development account is disabled or has been customized.");
            if (existing.UserName == username && role == FleetRoles.SuperAdmin)
                return IdentityResult.Success;

            // Identity rotates the security stamp when setting the username, invalidating prior sessions.
            var updated = await users.SetUserNameAsync(existing, username);
            if (updated.Succeeded && role == FleetRoles.Admin)
            {
                updated = await users.RemoveFromRoleAsync(existing, FleetRoles.Admin);
                if (updated.Succeeded)
                    updated = await users.AddToRoleAsync(existing, FleetRoles.SuperAdmin);
            }
            if (updated.Succeeded)
                await transaction.CommitAsync(cancellationToken);
            return updated;
        }

        var user = NewUser("admin@fleetos.local", confirmed: true);
        user.Id = DevelopmentAccountId;
        user.UserName = username;
        user.PasswordHash = users.PasswordHasher.HashPassword(user, "password");
        var result = await users.CreateAsync(user);
        if (result.Succeeded)
            result = await users.AddToRoleAsync(user, FleetRoles.SuperAdmin);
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
