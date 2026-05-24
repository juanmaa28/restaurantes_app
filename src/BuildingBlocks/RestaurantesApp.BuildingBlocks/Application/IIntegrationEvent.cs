namespace RestaurantesApp.BuildingBlocks.Application;

public interface IIntegrationEvent
{
    Guid EventId { get; }
    DateTimeOffset OccurredAt { get; }
}
