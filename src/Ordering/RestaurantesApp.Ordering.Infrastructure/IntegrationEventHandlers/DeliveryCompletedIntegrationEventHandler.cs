using MediatR;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Delivery.Application.IntegrationEvents;
using RestaurantesApp.Ordering.Application.Commands;

namespace RestaurantesApp.Ordering.Infrastructure.IntegrationEventHandlers;

public sealed class DeliveryCompletedIntegrationEventHandler(ISender sender)
    : IIntegrationEventHandler<DeliveryCompletedIntegrationEvent>
{
    public async Task HandleAsync(DeliveryCompletedIntegrationEvent @event, CancellationToken cancellationToken)
    {
        await sender.Send(new MarkOrderDeliveredCommand(@event.OrderId), cancellationToken);
    }
}
