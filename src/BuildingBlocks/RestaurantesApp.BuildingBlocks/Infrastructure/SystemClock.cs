using RestaurantesApp.BuildingBlocks.Application;

namespace RestaurantesApp.BuildingBlocks.Infrastructure;

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
