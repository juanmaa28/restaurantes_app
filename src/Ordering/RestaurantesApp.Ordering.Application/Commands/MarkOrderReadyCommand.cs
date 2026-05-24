using MediatR;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Ordering.Application.Abstractions;
using RestaurantesApp.Ordering.Application.IntegrationEvents;
using RestaurantesApp.Ordering.Domain.ValueObjects;

namespace RestaurantesApp.Ordering.Application.Commands;

public sealed record MarkOrderReadyCommand(Guid OrderId) : IRequest<Result>;

public sealed class MarkOrderReadyCommandHandler(
    IOrderRepository repository,
    ICurrentUserService currentUser,
    IClock clock,
    IIdGenerator idGenerator,
    IIntegrationEventBus eventBus) : IRequestHandler<MarkOrderReadyCommand, Result>
{
    public async Task<Result> Handle(MarkOrderReadyCommand request, CancellationToken cancellationToken)
    {
        var order = await repository.GetByIdAsync(OrderId.From(request.OrderId), cancellationToken);
        var result = order.MarkReady(currentUser.UserId, clock, idGenerator);
        if (!result.IsSuccess) return result;

        await repository.UpdateAsync(order, cancellationToken);
        await eventBus.PublishAsync(new OrderReadyForPickupIntegrationEvent(
            idGenerator.NewId(), clock.UtcNow,
            order.Id.Value, order.RestaurantId), cancellationToken);

        return result;
    }
}
