using MediatR;
using RestaurantesApp.BuildingBlocks.Application;

namespace RestaurantesApp.Ordering.Application.Commands;

public sealed record PlaceOrderCommand(
    Guid RestaurantId,
    Guid MenuId,
    string PaymentMethod,
    IReadOnlyList<OrderLineRequest> Lines) : IRequest<Result<Guid>>;

public sealed record OrderLineRequest(Guid ProductId, Guid CategoryId, int Quantity);
