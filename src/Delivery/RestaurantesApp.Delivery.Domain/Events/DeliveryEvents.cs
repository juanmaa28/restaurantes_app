using RestaurantesApp.BuildingBlocks.Domain;
using RestaurantesApp.Delivery.Domain.ValueObjects;

namespace RestaurantesApp.Delivery.Domain.Events;

public sealed record DeliveryQueuedDomainEvent(DeliveryId DeliveryId, Guid OrderId) : IDomainEvent;
public sealed record DeliveryAssignedDomainEvent(DeliveryId DeliveryId, CourierId CourierId) : IDomainEvent;
public sealed record DeliveryPickedUpDomainEvent(DeliveryId DeliveryId, CourierId CourierId) : IDomainEvent;
public sealed record DeliveryCompletedDomainEvent(DeliveryId DeliveryId, CourierId CourierId) : IDomainEvent;
public sealed record DeliveryReQueuedDomainEvent(DeliveryId DeliveryId, string Reason) : IDomainEvent;
public sealed record DeliveryCancelledDomainEvent(DeliveryId DeliveryId, Guid OrderId) : IDomainEvent;
