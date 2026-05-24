using FluentAssertions;
using RestaurantesApp.Delivery.Domain.Aggregates;
using RestaurantesApp.Delivery.Domain.Enums;
using RestaurantesApp.Delivery.Domain.ValueObjects;
using Xunit;

namespace RestaurantesApp.Delivery.Domain.Tests;

public class CourierTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.UtcNow;

    private static Courier CreateCourier() =>
        Courier.Register(CourierId.From(Guid.NewGuid()), "John Doe", "+1-555-0100", Now);

    [Fact]
    public void Register_StartsOffDuty()
    {
        var courier = CreateCourier();
        courier.Status.Should().Be(CourierStatus.OffDuty);
        courier.DomainEvents.Should().ContainSingle();
    }

    [Fact]
    public void GoAvailable_FromOffDuty_Succeeds()
    {
        var courier = CreateCourier();
        var result = courier.GoAvailable(Now);
        result.IsSuccess.Should().BeTrue();
        courier.Status.Should().Be(CourierStatus.Available);
    }

    [Fact]
    public void GoOffDuty_FromAvailable_Succeeds()
    {
        var courier = CreateCourier();
        courier.GoAvailable(Now);
        var result = courier.GoOffDuty(Now);
        result.IsSuccess.Should().BeTrue();
        courier.Status.Should().Be(CourierStatus.OffDuty);
    }

    [Fact]
    public void AssignTo_WhenAvailable_Succeeds()
    {
        var courier = CreateCourier();
        courier.GoAvailable(Now);
        var deliveryId = DeliveryId.From(Guid.NewGuid());
        var result = courier.AssignTo(deliveryId, Now);
        result.IsSuccess.Should().BeTrue();
        courier.Status.Should().Be(CourierStatus.Assigned);
        courier.CurrentDeliveryId.Should().Be(deliveryId);
    }

    [Fact]
    public void AssignTo_WhenOffDuty_Fails()
    {
        var courier = CreateCourier();
        var result = courier.AssignTo(DeliveryId.From(Guid.NewGuid()), Now);
        result.IsSuccess.Should().BeFalse();
        courier.Status.Should().Be(CourierStatus.OffDuty);
    }

    [Fact]
    public void MarkBusy_WhenAssigned_Succeeds()
    {
        var courier = CreateCourier();
        courier.GoAvailable(Now);
        courier.AssignTo(DeliveryId.From(Guid.NewGuid()), Now);
        var result = courier.MarkBusy(Now);
        result.IsSuccess.Should().BeTrue();
        courier.Status.Should().Be(CourierStatus.Busy);
    }

    [Fact]
    public void Release_WhenAssigned_ReturnsAvailable()
    {
        var courier = CreateCourier();
        courier.GoAvailable(Now);
        var deliveryId = DeliveryId.From(Guid.NewGuid());
        courier.AssignTo(deliveryId, Now);
        var result = courier.Release(Now);
        result.IsSuccess.Should().BeTrue();
        courier.Status.Should().Be(CourierStatus.Available);
        courier.CurrentDeliveryId.Should().BeNull();
    }

    [Fact]
    public void GoAvailable_WhenAssigned_Fails()
    {
        var courier = CreateCourier();
        courier.GoAvailable(Now);
        courier.AssignTo(DeliveryId.From(Guid.NewGuid()), Now);
        var result = courier.GoAvailable(Now);
        result.IsSuccess.Should().BeFalse();
    }

    [Fact]
    public void GoOffDuty_WhenAssigned_Fails()
    {
        var courier = CreateCourier();
        courier.GoAvailable(Now);
        courier.AssignTo(DeliveryId.From(Guid.NewGuid()), Now);
        var result = courier.GoOffDuty(Now);
        result.IsSuccess.Should().BeFalse();
    }
}
