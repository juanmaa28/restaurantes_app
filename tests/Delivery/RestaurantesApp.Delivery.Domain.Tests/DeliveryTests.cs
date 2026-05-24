using FluentAssertions;
using RestaurantesApp.Delivery.Domain.Enums;
using RestaurantesApp.Delivery.Domain.ValueObjects;
using Xunit;
using DeliveryAggregate = RestaurantesApp.Delivery.Domain.Aggregates.Delivery;

namespace RestaurantesApp.Delivery.Domain.Tests;

public class DeliveryTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.UtcNow;

    private static DeliveryAggregate CreateQueued() =>
        DeliveryAggregate.Enqueue(DeliveryId.From(Guid.NewGuid()), Guid.NewGuid(), Guid.NewGuid(), Now);

    [Fact]
    public void Enqueue_StartsInQueuedState()
    {
        var delivery = CreateQueued();
        delivery.Status.Should().Be(DeliveryStatus.Queued);
        delivery.DomainEvents.Should().ContainSingle();
    }

    [Fact]
    public void AssignTo_FromQueued_Succeeds()
    {
        var delivery = CreateQueued();
        var courierId = CourierId.From(Guid.NewGuid());
        var result = delivery.AssignTo(courierId, Now);
        result.IsSuccess.Should().BeTrue();
        delivery.Status.Should().Be(DeliveryStatus.Assigned);
        delivery.AssignedCourierId.Should().Be(courierId);
    }

    [Fact]
    public void AssignTo_FromPickedUp_Fails()
    {
        var delivery = CreateQueued();
        var courierId = CourierId.From(Guid.NewGuid());
        delivery.AssignTo(courierId, Now);
        delivery.MarkPickedUp(Now);
        var result = delivery.AssignTo(CourierId.From(Guid.NewGuid()), Now);
        result.IsSuccess.Should().BeFalse();
        delivery.Status.Should().Be(DeliveryStatus.PickedUp);
    }

    [Fact]
    public void Reject_FromAssigned_ReQueues()
    {
        var delivery = CreateQueued();
        delivery.AssignTo(CourierId.From(Guid.NewGuid()), Now);
        var result = delivery.Reject("Not available", Now);
        result.IsSuccess.Should().BeTrue();
        delivery.Status.Should().Be(DeliveryStatus.ReQueued);
        delivery.AssignedCourierId.Should().BeNull();
    }

    [Fact]
    public void AssignTo_FromReQueued_Succeeds()
    {
        var delivery = CreateQueued();
        delivery.AssignTo(CourierId.From(Guid.NewGuid()), Now);
        delivery.Reject("Reject", Now);
        var newCourier = CourierId.From(Guid.NewGuid());
        var result = delivery.AssignTo(newCourier, Now);
        result.IsSuccess.Should().BeTrue();
        delivery.Status.Should().Be(DeliveryStatus.Assigned);
        delivery.AssignedCourierId.Should().Be(newCourier);
    }

    [Fact]
    public void MarkPickedUp_FromAssigned_Succeeds()
    {
        var delivery = CreateQueued();
        delivery.AssignTo(CourierId.From(Guid.NewGuid()), Now);
        var result = delivery.MarkPickedUp(Now);
        result.IsSuccess.Should().BeTrue();
        delivery.Status.Should().Be(DeliveryStatus.PickedUp);
    }

    [Fact]
    public void MarkDelivered_FromPickedUp_Succeeds()
    {
        var delivery = CreateQueued();
        delivery.AssignTo(CourierId.From(Guid.NewGuid()), Now);
        delivery.MarkPickedUp(Now);
        var result = delivery.MarkDelivered(Now);
        result.IsSuccess.Should().BeTrue();
        delivery.Status.Should().Be(DeliveryStatus.Completed);
    }

    [Fact]
    public void MarkDelivered_FromAssigned_Fails()
    {
        var delivery = CreateQueued();
        delivery.AssignTo(CourierId.From(Guid.NewGuid()), Now);
        var result = delivery.MarkDelivered(Now);
        result.IsSuccess.Should().BeFalse();
        delivery.Status.Should().Be(DeliveryStatus.Assigned);
    }

    [Fact]
    public void Release_FromQueued_Cancels()
    {
        var delivery = CreateQueued();
        var result = delivery.Release("Order cancelled", Now);
        result.IsSuccess.Should().BeTrue();
        delivery.Status.Should().Be(DeliveryStatus.Cancelled);
    }

    [Fact]
    public void Release_FromCompleted_Fails()
    {
        var delivery = CreateQueued();
        delivery.AssignTo(CourierId.From(Guid.NewGuid()), Now);
        delivery.MarkPickedUp(Now);
        delivery.MarkDelivered(Now);
        var result = delivery.Release("Too late", Now);
        result.IsSuccess.Should().BeFalse();
    }
}
