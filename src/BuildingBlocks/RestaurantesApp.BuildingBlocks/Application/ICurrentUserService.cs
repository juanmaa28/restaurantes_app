namespace RestaurantesApp.BuildingBlocks.Application;

public interface ICurrentUserService
{
    Guid UserId { get; }
    IReadOnlyList<string> Roles { get; }
    Guid? RestaurantId { get; }
    bool IsAuthenticated { get; }
    bool HasPermission(string permission);
}
