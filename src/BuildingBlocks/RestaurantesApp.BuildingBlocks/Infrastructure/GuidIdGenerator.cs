using RestaurantesApp.BuildingBlocks.Application;

namespace RestaurantesApp.BuildingBlocks.Infrastructure;

public sealed class GuidIdGenerator : IIdGenerator
{
    public Guid NewId() => Guid.NewGuid();
}
