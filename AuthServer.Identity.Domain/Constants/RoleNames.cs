namespace AuthServer.Identity.Domain.Constants;

public static class RoleNames
{
    public const string SuperAdmin = "SuperAdmin";
    public const string LabManager = "LabManager";
    public const string LabTechnician = "LabTechnician";
    public const string Basic = "Basic";

    public static readonly IReadOnlySet<string> ProtectedSystemRoles =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            SuperAdmin,
            Basic
        };
}
