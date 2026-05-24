using MediatR;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Delivery.Application.IntegrationEvents;
using RestaurantesApp.Payments.Application.Commands;

namespace RestaurantesApp.Payments.Infrastructure.IntegrationEventHandlers;

public sealed class DeliveryCompletedIntegrationEventHandler(ISender sender)
    : IIntegrationEventHandler<DeliveryCompletedIntegrationEvent>
{
    public async Task HandleAsync(DeliveryCompletedIntegrationEvent @event, CancellationToken cancellationToken) =>
        await sender.Send(new CaptureCodPaymentCommand(@event.OrderId), cancellationToken);
}
