using MediatR;
using RestaurantesApp.Ordering.Application.Abstractions;
using RestaurantesApp.Ordering.Domain.ValueObjects;

namespace RestaurantesApp.Ordering.Application.Queries;

public sealed record GetOrderHistoryQuery(Guid OrderId) : IRequest<IReadOnlyList<OrderTransitionDto>?>;

public sealed record OrderTransitionDto(string From, string To, string? Reason, Guid TriggeredBy, DateTimeOffset At);

public sealed class GetOrderHistoryQueryHandler(IOrderRepository repository)
    : IRequestHandler<GetOrderHistoryQuery, IReadOnlyList<OrderTransitionDto>?>
{
    public async Task<IReadOnlyList<OrderTransitionDto>?> Handle(GetOrderHistoryQuery request, CancellationToken cancellationToken)
    {
        var order = await repository.FindByIdAsync(OrderId.From(request.OrderId), cancellationToken);
        if (order is null) return null;

        return order.Transitions
            .Select(t => new OrderTransitionDto(t.From.ToString(), t.To.ToString(), t.Reason, t.TriggeredByUserId, t.At))
            .ToList()
            .AsReadOnly();
    }
}
