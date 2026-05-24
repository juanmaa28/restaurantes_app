namespace RestaurantesApp.Identity.Domain.ValueObjects;

public static class RoleName
{
    public const string Customer = "Customer";
    public const string RestaurantManager = "RestaurantManager";
    public const string RestaurantStaff = "RestaurantStaff";
    public const string Courier = "Courier";
    public const string PlatformAdministrator = "PlatformAdministrator";

    private static readonly HashSet<string> All =
    [
        Customer, RestaurantManager, RestaurantStaff, Courier, PlatformAdministrator
    ];

    public static bool IsValid(string role) => All.Contains(role);

    public static IReadOnlySet<string> AllRoles => All;
}
