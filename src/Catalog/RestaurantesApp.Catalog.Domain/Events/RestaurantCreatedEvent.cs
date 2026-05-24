using RestaurantesApp.BuildingBlocks.Domain;
using RestaurantesApp.Catalog.Domain.ValueObjects;

namespace RestaurantesApp.Catalog.Domain.Events;

public sealed record RestaurantCreatedEvent(RestaurantId RestaurantId, string Name) : IDomainEvent;
