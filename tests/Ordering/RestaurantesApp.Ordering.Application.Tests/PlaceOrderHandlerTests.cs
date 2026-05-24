using FluentAssertions;
using NSubstitute;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Ordering.Application.Abstractions;
using RestaurantesApp.Ordering.Application.Commands;
using RestaurantesApp.Ordering.Domain.Aggregates;
using Xunit;

namespace RestaurantesApp.Ordering.Application.Tests;

public class PlaceOrderHandlerTests
{
    private readonly IOrderRepository _repository = Substitute.For<IOrderRepository>();
    private readonly ICatalogClient _catalog = Substitute.For<ICatalogClient>();
    private readonly ICurrentUserService _currentUser = Substitute.For<ICurrentUserService>();
    private readonly IIdGenerator _idGenerator = Substitute.For<IIdGenerator>();
    private readonly IClock _clock = Substitute.For<IClock>();
    private readonly IIntegrationEventBus _eventBus = Substitute.For<IIntegrationEventBus>();
    private readonly PlaceOrderCommandHandler _handler;

    private static readonly Guid ProductId = Guid.NewGuid();
    private static readonly Guid CategoryId = Guid.NewGuid();
    private static readonly Guid RestaurantId = Guid.NewGuid();
    private static readonly Guid MenuId = Guid.NewGuid();

    public PlaceOrderHandlerTests()
    {
        _idGenerator.NewId().Returns(Guid.NewGuid());
        _currentUser.UserId.Returns(Guid.NewGuid());
        _clock.UtcNow.Returns(DateTimeOffset.UtcNow);
        _handler = new PlaceOrderCommandHandler(
            _repository, _catalog, _currentUser, _idGenerator, _clock, _eventBus);
    }

    [Fact]
    public async Task Handle_ValidOrder_ReturnsSuccessAndPublishesEvent()
    {
        _catalog.GetProductAsync(RestaurantId, MenuId, CategoryId, ProductId, Arg.Any<CancellationToken>())
            .Returns(new ProductInfo(ProductId, "Margherita", 12.00m, "USD", true));

        var command = new PlaceOrderCommand(RestaurantId, MenuId, "Card",
            [new OrderLineRequest(ProductId, CategoryId, 2)]);

        var result = await _handler.Handle(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBe(Guid.Empty);
        await _repository.Received(1).AddAsync(Arg.Any<Order>(), Arg.Any<CancellationToken>());
        await _eventBus.Received(1).PublishAsync(Arg.Any<IIntegrationEvent>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_UnavailableProduct_ReturnsFailure()
    {
        _catalog.GetProductAsync(RestaurantId, MenuId, CategoryId, ProductId, Arg.Any<CancellationToken>())
            .Returns(new ProductInfo(ProductId, "Margherita", 12.00m, "USD", false));

        var command = new PlaceOrderCommand(RestaurantId, MenuId, "Card",
            [new OrderLineRequest(ProductId, CategoryId, 1)]);

        var result = await _handler.Handle(command, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("product-unavailable");
        await _repository.DidNotReceive().AddAsync(Arg.Any<Order>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ProductNotFound_ReturnsFailure()
    {
        _catalog.GetProductAsync(RestaurantId, MenuId, CategoryId, ProductId, Arg.Any<CancellationToken>())
            .Returns((ProductInfo?)null);

        var command = new PlaceOrderCommand(RestaurantId, MenuId, "Card",
            [new OrderLineRequest(ProductId, CategoryId, 1)]);

        var result = await _handler.Handle(command, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("product-not-found");
    }

    [Fact]
    public async Task Handle_InvalidPaymentMethod_ReturnsFailure()
    {
        var command = new PlaceOrderCommand(RestaurantId, MenuId, "BitCoin",
            [new OrderLineRequest(ProductId, CategoryId, 1)]);

        var result = await _handler.Handle(command, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("invalid-payment-method");
    }
}
