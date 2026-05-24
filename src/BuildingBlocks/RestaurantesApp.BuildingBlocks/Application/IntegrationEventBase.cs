namespace RestaurantesApp.BuildingBlocks.Application;

public abstract record IntegrationEventBase(Guid EventId, DateTimeOffset OccurredAt) : IIntegrationEvent;
