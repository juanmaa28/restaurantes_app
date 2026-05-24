using MediatR;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Delivery.Application.Abstractions;
using RestaurantesApp.Delivery.Domain.ValueObjects;

namespace RestaurantesApp.Delivery.Application.Deliveries.Commands;

public sealed record AcceptAssignmentCommand(Guid DeliveryId, Guid CourierId) : IRequest<Result>;

public sealed class AcceptAssignmentCommandHandler(
    IDeliveryRepository deliveryRepository,
    ICourierRepository courierRepository,
    IClock clock) : IRequestHandler<AcceptAssignmentCommand, Result>
{
    public async Task<Result> Handle(AcceptAssignmentCommand request, CancellationToken cancellationToken)
    {
        var delivery = await deliveryRepository.GetByIdAsync(DeliveryId.From(request.DeliveryId), cancellationToken);

        var requestedCourierId = CourierId.From(request.CourierId);
        if (delivery.AssignedCourierId != requestedCourierId)
            return Result.Failure("Delivery is not assigned to this courier.", "access-denied");

        var courier = await courierRepository.GetByIdAsync(requestedCourierId, cancellationToken);

        var result = courier.MarkBusy(clock.UtcNow);
        if (!result.IsSuccess) return result;

        await courierRepository.UpdateAsync(courier, cancellationToken);
        await deliveryRepository.UpdateAsync(delivery, cancellationToken);
        return Result.Success();
    }
}
