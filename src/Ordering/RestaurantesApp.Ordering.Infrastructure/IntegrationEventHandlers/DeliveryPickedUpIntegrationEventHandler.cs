using MediatR;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Delivery.Application.IntegrationEvents;
using RestaurantesApp.Ordering.Application.Commands;

namespace RestaurantesApp.Ordering.Infrastructure.IntegrationEventHandlers;

public sealed class DeliveryPickedUpIntegrationEventHandler(ISender sender)
    : IIntegrationEventHandler<DeliveryPickedUpIntegrationEvent>
{
    public async Task HandleAsync(DeliveryPickedUpIntegrationEvent @event, CancellationToken cancellationToken)
    {
        await sender.Send(new MarkOrderOutForDeliveryCommand(@event.OrderId), cancellationToken);
    }
}
