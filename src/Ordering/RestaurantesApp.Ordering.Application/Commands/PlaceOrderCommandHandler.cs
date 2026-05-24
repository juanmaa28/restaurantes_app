using MediatR;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Ordering.Application.Abstractions;
using RestaurantesApp.Ordering.Application.IntegrationEvents;
using RestaurantesApp.Ordering.Domain.Aggregates;
using RestaurantesApp.Ordering.Domain.Enums;
using RestaurantesApp.Ordering.Domain.ValueObjects;

namespace RestaurantesApp.Ordering.Application.Commands;

public sealed class PlaceOrderCommandHandler(
    IOrderRepository repository,
    ICatalogClient catalogClient,
    ICurrentUserService currentUser,
    IIdGenerator idGenerator,
    IClock clock,
    IIntegrationEventBus eventBus) : IRequestHandler<PlaceOrderCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(PlaceOrderCommand request, CancellationToken cancellationToken)
    {
        if (!Enum.TryParse<PaymentMethod>(request.PaymentMethod, ignoreCase: true, out var paymentMethod))
            return Result<Guid>.Failure($"Unknown payment method: {request.PaymentMethod}.", "invalid-payment-method");

        var items = new List<(Guid, string, Money, int)>();
        foreach (var line in request.Lines)
        {
            var product = await catalogClient.GetProductAsync(
                request.RestaurantId, request.MenuId, line.CategoryId, line.ProductId, cancellationToken);

            if (product is null)
                return Result<Guid>.Failure($"Product {line.ProductId} not found.", "product-not-found");
            if (!product.IsAvailable)
                return Result<Guid>.Failure($"Product '{product.Name}' is not available.", "product-unavailable");

            items.Add((product.Id, product.Name, Money.Of(product.Price, product.Currency), line.Quantity));
        }

        var orderId = OrderId.From(idGenerator.NewId());
        var order = Order.Place(orderId, currentUser.UserId, request.RestaurantId,
            paymentMethod, items, clock, idGenerator);

        await repository.AddAsync(order, cancellationToken);

        await eventBus.PublishAsync(new OrderPlacedIntegrationEvent(
            idGenerator.NewId(), clock.UtcNow,
            orderId.Value, currentUser.UserId,
            order.TotalAmount.Amount, order.TotalAmount.Currency,
            paymentMethod.ToString()), cancellationToken);

        return Result<Guid>.Success(orderId.Value);
    }
}
