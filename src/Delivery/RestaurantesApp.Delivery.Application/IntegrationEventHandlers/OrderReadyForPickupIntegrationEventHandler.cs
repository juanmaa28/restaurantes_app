using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Delivery.Application.Abstractions;
using RestaurantesApp.Delivery.Application.Services;
using RestaurantesApp.Delivery.Domain.ValueObjects;
using RestaurantesApp.Ordering.Application.IntegrationEvents;

namespace RestaurantesApp.Delivery.Application.IntegrationEventHandlers;

public sealed class OrderReadyForPickupIntegrationEventHandler(
    IDeliveryRepository deliveryRepository,
    AssignmentService assignmentService,
    IIdGenerator idGenerator,
    IClock clock) : IIntegrationEventHandler<OrderReadyForPickupIntegrationEvent>
{
    public async Task HandleAsync(OrderReadyForPickupIntegrationEvent @event, CancellationToken cancellationToken)
    {
        var deliveryId = DeliveryId.From(idGenerator.NewId());
        var delivery = Domain.Aggregates.Delivery.Enqueue(deliveryId, @event.OrderId, @event.RestaurantId, clock.UtcNow);
        await deliveryRepository.AddAsync(delivery, cancellationToken);
        await assignmentService.TryAssignAsync(delivery, cancellationToken);
    }
}
