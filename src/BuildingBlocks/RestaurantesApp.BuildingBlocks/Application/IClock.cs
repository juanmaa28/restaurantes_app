namespace RestaurantesApp.BuildingBlocks.Application;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
