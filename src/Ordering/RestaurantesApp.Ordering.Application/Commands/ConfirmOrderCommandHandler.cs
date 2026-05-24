using MediatR;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Ordering.Application.Abstractions;
using RestaurantesApp.Ordering.Domain.ValueObjects;

namespace RestaurantesApp.Ordering.Application.Commands;

public sealed class ConfirmOrderCommandHandler(
    IOrderRepository repository,
    ICurrentUserService currentUser,
    IClock clock,
    IIdGenerator idGenerator) : IRequestHandler<ConfirmOrderCommand, Result>
{
    public async Task<Result> Handle(ConfirmOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await repository.GetByIdAsync(OrderId.From(request.OrderId), cancellationToken);
        var result = order.Confirm(currentUser.UserId, clock, idGenerator);
        if (result.IsSuccess) await repository.UpdateAsync(order, cancellationToken);
        return result;
    }
}
