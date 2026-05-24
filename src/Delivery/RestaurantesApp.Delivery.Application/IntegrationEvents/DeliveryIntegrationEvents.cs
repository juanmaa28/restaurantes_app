using RestaurantesApp.BuildingBlocks.Application;

namespace RestaurantesApp.Delivery.Application.IntegrationEvents;

public sealed record DeliveryPickedUpIntegrationEvent(
    Guid EventId, DateTimeOffset OccurredAt,
    Guid DeliveryId, Guid OrderId, Guid CourierId)
    : IntegrationEventBase(EventId, OccurredAt);

public sealed record DeliveryCompletedIntegrationEvent(
    Guid EventId, DateTimeOffset OccurredAt,
    Guid DeliveryId, Guid OrderId, Guid CourierId)
    : IntegrationEventBase(EventId, OccurredAt);
