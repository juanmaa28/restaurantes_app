using MediatR;
using RestaurantesApp.Delivery.Application.Abstractions;
using RestaurantesApp.Delivery.Domain.ValueObjects;

namespace RestaurantesApp.Delivery.Application.Deliveries.Queries;

public sealed record GetDeliveryQuery(Guid DeliveryId) : IRequest<DeliveryDto?>;

public sealed record DeliveryDto(
    Guid Id,
    Guid OrderId,
    Guid RestaurantId,
    string Status,
    Guid? AssignedCourierId,
    DateTimeOffset QueuedAt,
    DateTimeOffset? AssignedAt,
    DateTimeOffset? PickedUpAt,
    DateTimeOffset? CompletedAt);

public sealed class GetDeliveryQueryHandler(IDeliveryRepository repository)
    : IRequestHandler<GetDeliveryQuery, DeliveryDto?>
{
    public async Task<DeliveryDto?> Handle(GetDeliveryQuery request, CancellationToken cancellationToken)
    {
        var delivery = await repository.FindByIdAsync(DeliveryId.From(request.DeliveryId), cancellationToken);
        return delivery is null ? null : Map(delivery);
    }

    internal static DeliveryDto Map(Domain.Aggregates.Delivery d) =>
        new(d.Id.Value, d.OrderId, d.RestaurantId, d.Status.ToString(),
            d.AssignedCourierId?.Value, d.QueuedAt, d.AssignedAt, d.PickedUpAt, d.CompletedAt);
}
