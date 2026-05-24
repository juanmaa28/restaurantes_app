using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Delivery.Application.Abstractions;
using RestaurantesApp.Ordering.Application.IntegrationEvents;

namespace RestaurantesApp.Delivery.Application.IntegrationEventHandlers;

public sealed class OrderCancelledIntegrationEventHandler(
    IDeliveryRepository deliveryRepository,
    ICourierRepository courierRepository,
    IClock clock) : IIntegrationEventHandler<OrderCancelledIntegrationEvent>
{
    public async Task HandleAsync(OrderCancelledIntegrationEvent @event, CancellationToken cancellationToken)
    {
        var delivery = await deliveryRepository.FindByOrderIdAsync(@event.OrderId, cancellationToken);
        if (delivery is null) return;

        if (delivery.AssignedCourierId.HasValue)
        {
            var courier = await courierRepository.FindByIdAsync(delivery.AssignedCourierId.Value, cancellationToken);
            if (courier is not null)
            {
                courier.Release(clock.UtcNow);
                await courierRepository.UpdateAsync(courier, cancellationToken);
            }
        }

        delivery.Release("Order cancelled", clock.UtcNow);
        await deliveryRepository.UpdateAsync(delivery, cancellationToken);
    }
}
