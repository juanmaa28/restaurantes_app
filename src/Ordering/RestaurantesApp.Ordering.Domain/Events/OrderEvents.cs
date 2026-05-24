using RestaurantesApp.BuildingBlocks.Domain;
using RestaurantesApp.Ordering.Domain.ValueObjects;

namespace RestaurantesApp.Ordering.Domain.Events;

public sealed record OrderPlacedEvent(OrderId OrderId, Guid CustomerId, Guid RestaurantId, decimal TotalAmount) : IDomainEvent;
public sealed record OrderConfirmedEvent(OrderId OrderId) : IDomainEvent;
public sealed record OrderPreparingEvent(OrderId OrderId) : IDomainEvent;
public sealed record OrderReadyEvent(OrderId OrderId, Guid RestaurantId) : IDomainEvent;
public sealed record OrderOutForDeliveryEvent(OrderId OrderId) : IDomainEvent;
public sealed record OrderDeliveredEvent(OrderId OrderId) : IDomainEvent;
public sealed record OrderCancelledEvent(OrderId OrderId, string? Reason) : IDomainEvent;
