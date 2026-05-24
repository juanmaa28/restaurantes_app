using RestaurantesApp.BuildingBlocks.Application;

namespace RestaurantesApp.Ordering.Application.IntegrationEvents;

public sealed record OrderPlacedIntegrationEvent(
    Guid EventId, DateTimeOffset OccurredAt,
    Guid OrderId, Guid CustomerId,
    decimal TotalAmount, string Currency, string PaymentMethod)
    : IntegrationEventBase(EventId, OccurredAt);

public sealed record OrderReadyForPickupIntegrationEvent(
    Guid EventId, DateTimeOffset OccurredAt,
    Guid OrderId, Guid RestaurantId)
    : IntegrationEventBase(EventId, OccurredAt);

public sealed record OrderCancelledIntegrationEvent(
    Guid EventId, DateTimeOffset OccurredAt,
    Guid OrderId, string? Reason)
    : IntegrationEventBase(EventId, OccurredAt);
