using MediatR;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Delivery.Application.Abstractions;
using RestaurantesApp.Delivery.Application.IntegrationEvents;
using RestaurantesApp.Delivery.Domain.ValueObjects;

namespace RestaurantesApp.Delivery.Application.Deliveries.Commands;

public sealed record MarkPickedUpCommand(Guid DeliveryId) : IRequest<Result>;

public sealed class MarkPickedUpCommandHandler(
    IDeliveryRepository deliveryRepository,
    IIdGenerator idGenerator,
    IClock clock,
    IIntegrationEventBus eventBus) : IRequestHandler<MarkPickedUpCommand, Result>
{
    public async Task<Result> Handle(MarkPickedUpCommand request, CancellationToken cancellationToken)
    {
        var delivery = await deliveryRepository.GetByIdAsync(DeliveryId.From(request.DeliveryId), cancellationToken);
        var result = delivery.MarkPickedUp(clock.UtcNow);
        if (!result.IsSuccess) return result;

        await deliveryRepository.UpdateAsync(delivery, cancellationToken);
        await eventBus.PublishAsync(new DeliveryPickedUpIntegrationEvent(
            idGenerator.NewId(), clock.UtcNow,
            delivery.Id.Value, delivery.OrderId, delivery.AssignedCourierId!.Value.Value), cancellationToken);

        return result;
    }
}
