using RestaurantesApp.BuildingBlocks.Domain;
using RestaurantesApp.Payments.Domain.ValueObjects;

namespace RestaurantesApp.Payments.Domain.Events;

public sealed record PaymentCreatedEvent(PaymentId PaymentId, Guid OrderId) : IDomainEvent;
public sealed record PaymentApprovedEvent(PaymentId PaymentId, Guid OrderId) : IDomainEvent;
public sealed record PaymentDeclinedEvent(PaymentId PaymentId, Guid OrderId, string Reason) : IDomainEvent;
public sealed record PaymentRefundedEvent(PaymentId PaymentId, Guid OrderId) : IDomainEvent;
