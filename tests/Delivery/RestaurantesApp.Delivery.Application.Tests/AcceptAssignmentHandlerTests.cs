using FluentAssertions;
using NSubstitute;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Delivery.Application.Abstractions;
using RestaurantesApp.Delivery.Application.Deliveries.Commands;
using RestaurantesApp.Delivery.Domain.ValueObjects;
using Xunit;
using Courier = RestaurantesApp.Delivery.Domain.Aggregates.Courier;
using DeliveryAggregate = RestaurantesApp.Delivery.Domain.Aggregates.Delivery;

namespace RestaurantesApp.Delivery.Application.Tests;

public class AcceptAssignmentHandlerTests
{
    private readonly IDeliveryRepository _deliveryRepository = Substitute.For<IDeliveryRepository>();
    private readonly ICourierRepository _courierRepository = Substitute.For<ICourierRepository>();
    private readonly IClock _clock = Substitute.For<IClock>();
    private readonly AcceptAssignmentCommandHandler _handler;

    private static readonly DateTimeOffset Now = DateTimeOffset.UtcNow;

    public AcceptAssignmentHandlerTests()
    {
        _clock.UtcNow.Returns(Now);
        _handler = new AcceptAssignmentCommandHandler(_deliveryRepository, _courierRepository, _clock);
    }

    private static (DeliveryAggregate delivery, Courier courier, CourierId courierId, DeliveryId deliveryId) BuildAssignedPair()
    {
        var deliveryId = DeliveryId.From(Guid.NewGuid());
        var delivery = DeliveryAggregate.Enqueue(deliveryId, Guid.NewGuid(), Guid.NewGuid(), Now);

        var courierId = CourierId.From(Guid.NewGuid());
        var courier = Courier.Register(courierId, "Diego", "555-0001", Now);
        courier.GoAvailable(Now);
        courier.AssignTo(deliveryId, Now);
        delivery.AssignTo(courierId, Now);

        return (delivery, courier, courierId, deliveryId);
    }

    [Fact]
    public async Task Handle_AssignedCourier_ReturnsSuccess()
    {
        var (delivery, courier, courierId, deliveryId) = BuildAssignedPair();

        _deliveryRepository.GetByIdAsync(deliveryId, Arg.Any<CancellationToken>()).Returns(delivery);
        _courierRepository.GetByIdAsync(courierId, Arg.Any<CancellationToken>()).Returns(courier);

        var result = await _handler.Handle(
            new AcceptAssignmentCommand(deliveryId.Value, courierId.Value),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        await _courierRepository.Received(1).UpdateAsync(courier, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WrongCourier_ReturnsAccessDenied()
    {
        var (delivery, _, _, deliveryId) = BuildAssignedPair();
        var otherCourierId = Guid.NewGuid();

        _deliveryRepository.GetByIdAsync(deliveryId, Arg.Any<CancellationToken>()).Returns(delivery);

        var result = await _handler.Handle(
            new AcceptAssignmentCommand(deliveryId.Value, otherCourierId),
            CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("access-denied");
        await _courierRepository.DidNotReceive().GetByIdAsync(Arg.Any<CourierId>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_UnassignedDelivery_ReturnsAccessDenied()
    {
        var deliveryId = DeliveryId.From(Guid.NewGuid());
        var delivery = DeliveryAggregate.Enqueue(deliveryId, Guid.NewGuid(), Guid.NewGuid(), Now);

        _deliveryRepository.GetByIdAsync(deliveryId, Arg.Any<CancellationToken>()).Returns(delivery);

        var result = await _handler.Handle(
            new AcceptAssignmentCommand(deliveryId.Value, Guid.NewGuid()),
            CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("access-denied");
    }
}
