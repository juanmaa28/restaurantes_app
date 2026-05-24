using MediatR;
using RestaurantesApp.Delivery.Application.Abstractions;
using RestaurantesApp.Delivery.Domain.Enums;

namespace RestaurantesApp.Delivery.Application.Deliveries.Queries;

public sealed record ListQueuedDeliveriesQuery : IRequest<IReadOnlyList<DeliveryDto>>;

public sealed class ListQueuedDeliveriesQueryHandler(IDeliveryRepository repository)
    : IRequestHandler<ListQueuedDeliveriesQuery, IReadOnlyList<DeliveryDto>>
{
    public Task<IReadOnlyList<DeliveryDto>> Handle(ListQueuedDeliveriesQuery request, CancellationToken cancellationToken)
    {
        var queued = repository.GetByStatus(DeliveryStatus.Queued)
            .Concat(repository.GetByStatus(DeliveryStatus.ReQueued))
            .OrderBy(d => d.QueuedAt)
            .Select(GetDeliveryQueryHandler.Map)
            .ToList();

        return Task.FromResult<IReadOnlyList<DeliveryDto>>(queued);
    }
}
