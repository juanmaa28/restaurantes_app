using RestaurantesApp.BuildingBlocks.Application;

namespace RestaurantesApp.BuildingBlocks.Infrastructure;

public sealed class AnonymousCurrentUserService : ICurrentUserService
{
    public Guid UserId => Guid.Empty;
    public IReadOnlyList<string> Roles => [];
    public Guid? RestaurantId => null;
    public bool IsAuthenticated => false;
    public bool HasPermission(string permission) => false;
}
