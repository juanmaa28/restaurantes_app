using MediatR;
using RestaurantesApp.Delivery.Application.Abstractions;
using RestaurantesApp.Delivery.Domain.ValueObjects;

namespace RestaurantesApp.Delivery.Application.Couriers.Queries;

public sealed record GetCourierQuery(Guid CourierId) : IRequest<CourierDto?>;

public sealed record CourierDto(
    Guid Id, string Name, string Phone, string Status,
    Guid? CurrentDeliveryId, DateTimeOffset RegisteredAt, DateTimeOffset? StatusChangedAt);

public sealed class GetCourierQueryHandler(ICourierRepository repository)
    : IRequestHandler<GetCourierQuery, CourierDto?>
{
    public async Task<CourierDto?> Handle(GetCourierQuery request, CancellationToken cancellationToken)
    {
        var courier = await repository.FindByIdAsync(CourierId.From(request.CourierId), cancellationToken);
        if (courier is null) return null;
        return new CourierDto(
            courier.Id.Value, courier.Name, courier.Phone, courier.Status.ToString(),
            courier.CurrentDeliveryId?.Value, courier.RegisteredAt, courier.StatusChangedAt);
    }
}
