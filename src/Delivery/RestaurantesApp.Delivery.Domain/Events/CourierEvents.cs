using RestaurantesApp.BuildingBlocks.Domain;
using RestaurantesApp.Delivery.Domain.ValueObjects;

namespace RestaurantesApp.Delivery.Domain.Events;

public sealed record CourierRegisteredDomainEvent(CourierId CourierId, string Name) : IDomainEvent;
public sealed record CourierBecameAvailableDomainEvent(CourierId CourierId) : IDomainEvent;
public sealed record CourierWentOffDutyDomainEvent(CourierId CourierId) : IDomainEvent;
