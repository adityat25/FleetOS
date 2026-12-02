namespace FleetOS.Application.Authentication;

public static class FleetPermissions
{
    public const string Admin = "Staff.Admin";
    public const string OperationsRead = "Operations.Read";
    public const string OperationsWrite = "Operations.Write";
    public const string Billing = "Billing.Manage";
    public const string OperationalCosts = "Operations.Costs";
    public const string Copilot = "Copilot.Use";
    public const string MaintenancePredictions = "Maintenance.Predictions";
    public const string BackgroundJobs = "Jobs.Manage";

    public static readonly IReadOnlyList<FleetPermission> Configurable = Array.AsReadOnly(new[]
    {
        new FleetPermission(OperationsRead, "Read fleet operations", "View fleet, dispatch, maintenance, and operational reports.", RoleGrants.OperationsRead),
        new FleetPermission(OperationsWrite, "Edit fleet operations", "Create and update operational records. Requires fleet read access and operational costs.", RoleGrants.OperationsWrite),
        new FleetPermission(OperationalCosts, "View operational costs", "View costs and financial fields on fleet records.", RoleGrants.OperationalCosts),
        new FleetPermission(Billing, "Manage billing and finance", "Manage invoices, payments, loans, and financial reports. Requires operational costs.", RoleGrants.Billing),
        new FleetPermission(MaintenancePredictions, "View maintenance predictions", "See upcoming maintenance concerns on the overview. Requires fleet read access.", RoleGrants.MaintenancePredictions),
        new FleetPermission(Copilot, "Use Fleet Copilot", "Open Copilot and send questions.", RoleGrants.Copilot),
        new FleetPermission(BackgroundJobs, "Manage background jobs", "Open Hangfire and manage scheduled jobs.", RoleGrants.BackgroundJobs)
    });

    public static RoleGrants DefaultGrants(string role) => role switch
    {
        FleetRoles.Admin => RoleGrants.All,
        FleetRoles.Operations => RoleGrants.OperationsRead | RoleGrants.OperationsWrite | RoleGrants.OperationalCosts,
        FleetRoles.Finance => RoleGrants.Billing | RoleGrants.OperationalCosts,
        FleetRoles.Viewer => RoleGrants.OperationsRead,
        _ => RoleGrants.None
    };

    public static string[] ForRole(string role, RoleGrants grants)
    {
        var keys = Configurable.Where(permission => grants.HasFlag(permission.Grant)).Select(permission => permission.Key);
        return (FleetRoles.IsAdministrator(role) ? keys.Prepend(Admin) : keys).ToArray();
    }
}

public sealed record FleetPermission(string Key, string Label, string Description, RoleGrants Grant);

[Flags]
public enum RoleGrants
{
    None = 0,
    OperationsRead = 1,
    OperationsWrite = 2,
    OperationalCosts = 4,
    Billing = 8,
    MaintenancePredictions = 16,
    Copilot = 32,
    BackgroundJobs = 64,
    All = OperationsRead | OperationsWrite | OperationalCosts | Billing | MaintenancePredictions | Copilot | BackgroundJobs
}
