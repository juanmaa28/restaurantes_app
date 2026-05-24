using FluentAssertions;
using RestaurantesApp.BuildingBlocks.Infrastructure;
using RestaurantesApp.Ordering.Domain.Aggregates;
using RestaurantesApp.Ordering.Domain.Enums;
using RestaurantesApp.Ordering.Domain.ValueObjects;
using Xunit;

namespace RestaurantesApp.Ordering.Domain.Tests;

public class OrderTests
{
    private static readonly SystemClock Clock = new();
    private static readonly GuidIdGenerator IdGen = new();

    private static Order PlaceOrder(PaymentMethod method = PaymentMethod.Card)
    {
        var id = OrderId.From(Guid.NewGuid());
        var items = new List<(Guid, string, Money, int)>
        {
            (Guid.NewGuid(), "Burger", Money.Of(9.99m, "USD"), 2)
        };
        return Order.Place(id, Guid.NewGuid(), Guid.NewGuid(), method, items, Clock, IdGen);
    }

    [Fact]
    public void Place_SetsStatusPendingAndRaisesEvent()
    {
        var order = PlaceOrder();
        order.Status.Should().Be(OrderStatus.Pending);
        order.DomainEvents.Should().ContainSingle();
    }

    [Fact]
    public void Place_EmptyLines_Throws()
    {
        var id = OrderId.From(Guid.NewGuid());
        var act = () => Order.Place(id, Guid.NewGuid(), Guid.NewGuid(),
            PaymentMethod.Card, [], Clock, IdGen);
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Place_CalculatesTotalFromLines()
    {
        var order = PlaceOrder();
        order.TotalAmount.Amount.Should().Be(19.98m);
    }

    [Fact]
    public void Confirm_FromPending_Succeeds()
    {
        var order = PlaceOrder();
        var result = order.Confirm(Guid.NewGuid(), Clock, IdGen);
        result.IsSuccess.Should().BeTrue();
        order.Status.Should().Be(OrderStatus.Confirmed);
    }

    [Fact]
    public void Confirm_FromConfirmed_Fails()
    {
        var order = PlaceOrder();
        order.Confirm(Guid.NewGuid(), Clock, IdGen);
        var result = order.Confirm(Guid.NewGuid(), Clock, IdGen);
        result.IsSuccess.Should().BeFalse();
    }

    [Fact]
    public void FullHappyPath_PendingToDelivered()
    {
        var actor = Guid.NewGuid();
        var order = PlaceOrder();

        order.Confirm(actor, Clock, IdGen).IsSuccess.Should().BeTrue();
        order.StartPreparing(actor, Clock, IdGen).IsSuccess.Should().BeTrue();
        order.MarkReady(actor, Clock, IdGen).IsSuccess.Should().BeTrue();
        order.MarkOutForDelivery(actor, Clock, IdGen).IsSuccess.Should().BeTrue();
        order.MarkDelivered(actor, Clock, IdGen).IsSuccess.Should().BeTrue();

        order.Status.Should().Be(OrderStatus.Delivered);
    }

    [Fact]
    public void Cancel_FromPending_Succeeds_ForCustomer()
    {
        var order = PlaceOrder();
        var result = order.Cancel(Guid.NewGuid(), null, isRestaurant: false, Clock, IdGen);
        result.IsSuccess.Should().BeTrue();
        order.Status.Should().Be(OrderStatus.Cancelled);
    }

    [Fact]
    public void Cancel_FromPreparing_Fails_ForCustomer()
    {
        var actor = Guid.NewGuid();
        var order = PlaceOrder();
        order.Confirm(actor, Clock, IdGen);
        order.StartPreparing(actor, Clock, IdGen);

        var result = order.Cancel(Guid.NewGuid(), null, isRestaurant: false, Clock, IdGen);
        result.IsSuccess.Should().BeFalse();
    }

    [Fact]
    public void Cancel_FromPreparing_Succeeds_ForRestaurant()
    {
        var actor = Guid.NewGuid();
        var order = PlaceOrder();
        order.Confirm(actor, Clock, IdGen);
        order.StartPreparing(actor, Clock, IdGen);

        var result = order.Cancel(Guid.NewGuid(), "Kitchen issue", isRestaurant: true, Clock, IdGen);
        result.IsSuccess.Should().BeTrue();
        order.Status.Should().Be(OrderStatus.Cancelled);
    }
}
