using MediatR;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Ordering.Application.Abstractions;
using RestaurantesApp.Ordering.Domain.ValueObjects;

namespace RestaurantesApp.Ordering.Application.Commands;

public sealed record StartPreparingOrderCommand(Guid OrderId) : IRequest<Result>;

public sealed class StartPreparingOrderCommandHandler(
    IOrderRepository repository,
    ICurrentUserService currentUser,
    IClock clock,
    IIdGenerator idGenerator) : IRequestHandler<StartPreparingOrderCommand, Result>
{
    public async Task<Result> Handle(StartPreparingOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await repository.GetByIdAsync(Domain.ValueObjects.OrderId.From(request.OrderId), cancellationToken);
        var result = order.StartPreparing(currentUser.UserId, clock, idGenerator);
        if (result.IsSuccess) await repository.UpdateAsync(order, cancellationToken);
        return result;
    }
}
