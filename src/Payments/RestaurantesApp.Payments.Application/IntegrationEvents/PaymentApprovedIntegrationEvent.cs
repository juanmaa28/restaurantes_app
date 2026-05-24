using RestaurantesApp.BuildingBlocks.Application;

namespace RestaurantesApp.Payments.Application.IntegrationEvents;

public sealed record PaymentApprovedIntegrationEvent(
    Guid EventId,
    DateTimeOffset OccurredAt,
    Guid PaymentId,
    Guid OrderId) : IntegrationEventBase(EventId, OccurredAt);

public sealed record PaymentDeclinedIntegrationEvent(
    Guid EventId,
    DateTimeOffset OccurredAt,
    Guid PaymentId,
    Guid OrderId,
    string Reason) : IntegrationEventBase(EventId, OccurredAt);
