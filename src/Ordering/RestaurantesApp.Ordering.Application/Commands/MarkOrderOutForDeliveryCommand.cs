using MediatR;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Ordering.Application.Abstractions;
using RestaurantesApp.Ordering.Domain.ValueObjects;

namespace RestaurantesApp.Ordering.Application.Commands;

public sealed record MarkOrderOutForDeliveryCommand(Guid OrderId) : IRequest<Result>;

public sealed class MarkOrderOutForDeliveryCommandHandler(
    IOrderRepository repository,
    ICurrentUserService currentUser,
    IClock clock,
    IIdGenerator idGenerator) : IRequestHandler<MarkOrderOutForDeliveryCommand, Result>
{
    public async Task<Result> Handle(MarkOrderOutForDeliveryCommand request, CancellationToken cancellationToken)
    {
        var order = await repository.GetByIdAsync(OrderId.From(request.OrderId), cancellationToken);
        var result = order.MarkOutForDelivery(currentUser.UserId, clock, idGenerator);
        if (result.IsSuccess) await repository.UpdateAsync(order, cancellationToken);
        return result;
    }
}
