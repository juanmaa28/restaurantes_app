using MediatR;
using RestaurantesApp.Ordering.Application.Abstractions;
using RestaurantesApp.Ordering.Domain.ValueObjects;

namespace RestaurantesApp.Ordering.Application.Queries;

public sealed record GetOrderQuery(Guid OrderId) : IRequest<OrderDto?>;

public sealed record OrderDto(
    Guid Id,
    Guid CustomerId,
    Guid RestaurantId,
    string Status,
    string PaymentMethod,
    decimal TotalAmount,
    string Currency,
    Guid? PaymentId,
    DateTimeOffset PlacedAt,
    long Version,
    IReadOnlyList<OrderLineDto> Lines);

public sealed record OrderLineDto(Guid ProductId, string ProductName, decimal UnitPrice, int Quantity, decimal LineTotal);

public sealed class GetOrderQueryHandler(IOrderRepository repository)
    : IRequestHandler<GetOrderQuery, OrderDto?>
{
    public async Task<OrderDto?> Handle(GetOrderQuery request, CancellationToken cancellationToken)
    {
        var order = await repository.FindByIdAsync(OrderId.From(request.OrderId), cancellationToken);
        if (order is null) return null;

        return new OrderDto(
            order.Id.Value,
            order.CustomerId,
            order.RestaurantId,
            order.Status.ToString(),
            order.PaymentMethod.ToString(),
            order.TotalAmount.Amount,
            order.TotalAmount.Currency,
            order.PaymentId,
            order.PlacedAt,
            repository.GetVersion(order.Id),
            order.Lines.Select(l => new OrderLineDto(
                l.ProductId, l.ProductName, l.UnitPrice.Amount, l.Quantity, l.LineTotal.Amount)).ToList());
    }
}
