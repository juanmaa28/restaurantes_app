using MediatR;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Ordering.Application.Abstractions;
using RestaurantesApp.Ordering.Domain.ValueObjects;

namespace RestaurantesApp.Ordering.Application.Commands;

public sealed record MarkOrderDeliveredCommand(Guid OrderId) : IRequest<Result>;

public sealed class MarkOrderDeliveredCommandHandler(
    IOrderRepository repository,
    ICurrentUserService currentUser,
    IClock clock,
    IIdGenerator idGenerator) : IRequestHandler<MarkOrderDeliveredCommand, Result>
{
    public async Task<Result> Handle(MarkOrderDeliveredCommand request, CancellationToken cancellationToken)
    {
        var order = await repository.GetByIdAsync(OrderId.From(request.OrderId), cancellationToken);
        var result = order.MarkDelivered(currentUser.UserId, clock, idGenerator);
        if (result.IsSuccess) await repository.UpdateAsync(order, cancellationToken);
        return result;
    }
}
