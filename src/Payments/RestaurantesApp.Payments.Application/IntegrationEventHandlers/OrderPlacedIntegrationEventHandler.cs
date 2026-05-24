using MediatR;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Ordering.Application.IntegrationEvents;
using RestaurantesApp.Payments.Application.Commands;

namespace RestaurantesApp.Payments.Application.IntegrationEventHandlers;

public sealed class OrderPlacedIntegrationEventHandler(ISender sender)
    : IIntegrationEventHandler<OrderPlacedIntegrationEvent>
{
    public async Task HandleAsync(OrderPlacedIntegrationEvent @event, CancellationToken cancellationToken)
    {
        await sender.Send(new CreatePaymentCommand(
            @event.OrderId,
            @event.CustomerId,
            @event.TotalAmount,
            @event.Currency,
            @event.PaymentMethod), cancellationToken);
    }
}
