using MediatR;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Delivery.Application.Abstractions;
using RestaurantesApp.Delivery.Application.Services;
using RestaurantesApp.Delivery.Domain.ValueObjects;

namespace RestaurantesApp.Delivery.Application.Deliveries.Commands;

public sealed record RejectAssignmentCommand(Guid DeliveryId, Guid CourierId, string Reason) : IRequest<Result>;

public sealed class RejectAssignmentCommandHandler(
    IDeliveryRepository deliveryRepository,
    ICourierRepository courierRepository,
    AssignmentService assignmentService,
    IClock clock) : IRequestHandler<RejectAssignmentCommand, Result>
{
    public async Task<Result> Handle(RejectAssignmentCommand request, CancellationToken cancellationToken)
    {
        var delivery = await deliveryRepository.GetByIdAsync(DeliveryId.From(request.DeliveryId), cancellationToken);

        var requestedCourierId = CourierId.From(request.CourierId);
        if (delivery.AssignedCourierId != requestedCourierId)
            return Result.Failure("Delivery is not assigned to this courier.", "access-denied");

        var courier = await courierRepository.GetByIdAsync(requestedCourierId, cancellationToken);

        var rejectResult = delivery.Reject(request.Reason, clock.UtcNow);
        if (!rejectResult.IsSuccess) return rejectResult;

        courier.Release(clock.UtcNow);

        await deliveryRepository.UpdateAsync(delivery, cancellationToken);
        await courierRepository.UpdateAsync(courier, cancellationToken);

        await assignmentService.TryAssignAsync(delivery, cancellationToken);
        return Result.Success();
    }
}
