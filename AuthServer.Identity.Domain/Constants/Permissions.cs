namespace AuthServer.Identity.Domain.Constants;

public static class Permissions
{
    public static class Laboratories
    {
        public const string View = "Permissions.Laboratories.View";
        public const string Create = "Permissions.Laboratories.Create";
        public const string Edit = "Permissions.Laboratories.Edit";
        public const string Delete = "Permissions.Laboratories.Delete";
    }

    public static readonly IReadOnlyList<string> All =
    [
        Laboratories.View,
        Laboratories.Create,
        Laboratories.Edit,
        Laboratories.Delete
    ];

    public static readonly IReadOnlySet<string> AllSet =
        new HashSet<string>(All, StringComparer.Ordinal);
}
