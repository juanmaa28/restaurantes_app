using MediatR;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Delivery.Application.Abstractions;
using RestaurantesApp.Delivery.Application.IntegrationEvents;
using RestaurantesApp.Delivery.Domain.ValueObjects;

namespace RestaurantesApp.Delivery.Application.Deliveries.Commands;

public sealed record MarkDeliveredCommand(Guid DeliveryId) : IRequest<Result>;

public sealed class MarkDeliveredCommandHandler(
    IDeliveryRepository deliveryRepository,
    ICourierRepository courierRepository,
    IIdGenerator idGenerator,
    IClock clock,
    IIntegrationEventBus eventBus) : IRequestHandler<MarkDeliveredCommand, Result>
{
    public async Task<Result> Handle(MarkDeliveredCommand request, CancellationToken cancellationToken)
    {
        var delivery = await deliveryRepository.GetByIdAsync(DeliveryId.From(request.DeliveryId), cancellationToken);
        var courierId = delivery.AssignedCourierId
            ?? throw new InvalidOperationException("Delivery has no assigned courier.");

        var result = delivery.MarkDelivered(clock.UtcNow);
        if (!result.IsSuccess) return result;

        var courier = await courierRepository.GetByIdAsync(courierId, cancellationToken);
        courier.Release(clock.UtcNow);

        await deliveryRepository.UpdateAsync(delivery, cancellationToken);
        await courierRepository.UpdateAsync(courier, cancellationToken);

        await eventBus.PublishAsync(new DeliveryCompletedIntegrationEvent(
            idGenerator.NewId(), clock.UtcNow,
            delivery.Id.Value, delivery.OrderId, courierId.Value), cancellationToken);

        return result;
    }
}
