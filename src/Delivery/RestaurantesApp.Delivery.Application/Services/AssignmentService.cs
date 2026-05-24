using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Delivery.Application.Abstractions;
using RestaurantesApp.Delivery.Domain.Aggregates;
using RestaurantesApp.Delivery.Domain.Enums;

namespace RestaurantesApp.Delivery.Application.Services;

public sealed class AssignmentService(
    ICourierRepository courierRepository,
    IDeliveryRepository deliveryRepository,
    ICourierSelector courierSelector,
    IClock clock)
{
    public async Task TryAssignAsync(Domain.Aggregates.Delivery delivery, CancellationToken cancellationToken)
    {
        if (delivery.Status != DeliveryStatus.Queued && delivery.Status != DeliveryStatus.ReQueued)
            return;

        var available = courierRepository.GetByStatus(CourierStatus.Available);
        var selected = courierSelector.SelectNext(available);
        if (selected is null) return;

        var assignResult = delivery.AssignTo(selected.Id, clock.UtcNow);
        if (!assignResult.IsSuccess) return;

        selected.AssignTo(delivery.Id, clock.UtcNow);

        await deliveryRepository.UpdateAsync(delivery, cancellationToken);
        await courierRepository.UpdateAsync(selected, cancellationToken);
    }

    public async Task TryAssignQueuedAsync(CancellationToken cancellationToken)
    {
        var queued = deliveryRepository.GetByStatus(DeliveryStatus.Queued)
            .Concat(deliveryRepository.GetByStatus(DeliveryStatus.ReQueued))
            .OrderBy(d => d.QueuedAt)
            .FirstOrDefault();

        if (queued is null) return;
        await TryAssignAsync(queued, cancellationToken);
    }
}
