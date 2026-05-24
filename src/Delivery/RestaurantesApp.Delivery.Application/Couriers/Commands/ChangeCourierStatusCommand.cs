using MediatR;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Delivery.Application.Abstractions;
using RestaurantesApp.Delivery.Application.Services;
using RestaurantesApp.Delivery.Domain.ValueObjects;

namespace RestaurantesApp.Delivery.Application.Couriers.Commands;

public sealed record ChangeCourierStatusCommand(Guid CourierId, string Status) : IRequest<Result>;

public sealed class ChangeCourierStatusCommandHandler(
    ICourierRepository repository,
    AssignmentService assignmentService,
    IClock clock) : IRequestHandler<ChangeCourierStatusCommand, Result>
{
    public async Task<Result> Handle(ChangeCourierStatusCommand request, CancellationToken cancellationToken)
    {
        var courier = await repository.GetByIdAsync(CourierId.From(request.CourierId), cancellationToken);

        var result = request.Status.ToLowerInvariant() switch
        {
            "available" => courier.GoAvailable(clock.UtcNow),
            "offduty" => courier.GoOffDuty(clock.UtcNow),
            _ => Result.Failure($"Unknown status: {request.Status}.", "invalid-courier-status")
        };

        if (!result.IsSuccess) return result;
        await repository.UpdateAsync(courier, cancellationToken);

        if (request.Status.ToLowerInvariant() == "available")
            await assignmentService.TryAssignQueuedAsync(cancellationToken);

        return result;
    }
}
