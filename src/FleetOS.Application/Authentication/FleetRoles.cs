namespace FleetOS.Application.Authentication;

public static class FleetRoles
{
    public const string SuperAdmin = "SuperAdmin";
    public const string Admin = "Admin";
    public const string Operations = "Operations";
    public const string Finance = "Finance";
    public const string Viewer = "Viewer";

    public static readonly IReadOnlyList<string> All = Array.AsReadOnly(new[] { SuperAdmin, Admin, Operations, Finance, Viewer });

    public static bool IsAdministrator(string role) => role is Admin or SuperAdmin;
}
