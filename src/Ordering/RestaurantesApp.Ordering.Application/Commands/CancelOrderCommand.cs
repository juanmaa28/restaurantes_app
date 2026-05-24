using MediatR;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Ordering.Application.Abstractions;
using RestaurantesApp.Ordering.Application.IntegrationEvents;
using RestaurantesApp.Ordering.Domain.ValueObjects;

namespace RestaurantesApp.Ordering.Application.Commands;

public sealed record CancelOrderCommand(Guid OrderId, string? Reason) : IRequest<Result>;

public sealed class CancelOrderCommandHandler(
    IOrderRepository repository,
    ICurrentUserService currentUser,
    IClock clock,
    IIdGenerator idGenerator,
    IIntegrationEventBus eventBus) : IRequestHandler<CancelOrderCommand, Result>
{
    public async Task<Result> Handle(CancelOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await repository.GetByIdAsync(OrderId.From(request.OrderId), cancellationToken);
        var isRestaurant = currentUser.Roles.Contains("RestaurantManager") || currentUser.Roles.Contains("RestaurantStaff");
        var result = order.Cancel(currentUser.UserId, request.Reason, isRestaurant, clock, idGenerator);
        if (!result.IsSuccess) return result;

        await repository.UpdateAsync(order, cancellationToken);
        await eventBus.PublishAsync(new OrderCancelledIntegrationEvent(
            idGenerator.NewId(), clock.UtcNow,
            order.Id.Value, request.Reason), cancellationToken);

        return result;
    }
}
