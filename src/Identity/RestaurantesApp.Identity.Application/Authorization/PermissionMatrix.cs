using RestaurantesApp.Identity.Domain.ValueObjects;

namespace RestaurantesApp.Identity.Application.Authorization;

public static class Permission
{
    public const string BrowseMenus = "catalog:browse";
    public const string ManageMenu = "catalog:manage";
    public const string PlaceOrder = "ordering:place";
    public const string ViewOwnOrders = "ordering:view-own";
    public const string ConfirmOrder = "ordering:confirm";
    public const string ManageOrder = "ordering:manage";
    public const string ViewAllOrders = "ordering:view-all";
    public const string ViewOwnPayments = "payments:view-own";
    public const string RefundPayment = "payments:refund";
    public const string ManageDelivery = "delivery:manage";
    public const string CourierOperations = "delivery:courier-ops";
    public const string ManageUsers = "identity:manage-users";
    public const string ViewAllData = "platform:view-all";
}

public static class PermissionMatrix
{
    private static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> Matrix =
        new Dictionary<string, IReadOnlyList<string>>
        {
            [RoleName.Customer] =
            [
                Permission.BrowseMenus,
                Permission.PlaceOrder,
                Permission.ViewOwnOrders
            ],
            [RoleName.RestaurantManager] =
            [
                Permission.BrowseMenus,
                Permission.ManageMenu,
                Permission.ConfirmOrder,
                Permission.ManageOrder,
                Permission.ViewAllOrders,
                Permission.RefundPayment
            ],
            [RoleName.RestaurantStaff] =
            [
                Permission.BrowseMenus,
                Permission.ManageMenu,
                Permission.ConfirmOrder,
                Permission.ManageOrder,
                Permission.ViewAllOrders
            ],
            [RoleName.Courier] =
            [
                Permission.CourierOperations,
                Permission.ManageDelivery
            ],
            [RoleName.PlatformAdministrator] =
            [
                Permission.BrowseMenus,
                Permission.ManageMenu,
                Permission.PlaceOrder,
                Permission.ViewOwnOrders,
                Permission.ConfirmOrder,
                Permission.ManageOrder,
                Permission.ViewAllOrders,
                Permission.ViewOwnPayments,
                Permission.RefundPayment,
                Permission.ManageDelivery,
                Permission.CourierOperations,
                Permission.ManageUsers,
                Permission.ViewAllData
            ]
        };

    public static IReadOnlyList<string> GetPermissions(string role) =>
        Matrix.TryGetValue(role, out var perms) ? perms : [];

    public static bool HasPermission(string role, string permission) =>
        GetPermissions(role).Contains(permission);

    public static bool AnyRoleHasPermission(IEnumerable<string> roles, string permission) =>
        roles.Any(r => HasPermission(r, permission));

    public static IReadOnlyDictionary<string, IReadOnlyList<string>> All => Matrix;
}
