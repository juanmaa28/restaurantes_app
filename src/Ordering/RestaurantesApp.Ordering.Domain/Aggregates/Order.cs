using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.BuildingBlocks.Domain;
using RestaurantesApp.Ordering.Domain.Entities;
using RestaurantesApp.Ordering.Domain.Enums;
using RestaurantesApp.Ordering.Domain.Events;
using RestaurantesApp.Ordering.Domain.ValueObjects;

namespace RestaurantesApp.Ordering.Domain.Aggregates;

public sealed class Order : AggregateRoot<OrderId>
{
    private readonly List<OrderLine> _lines = [];
    private readonly List<OrderStateTransition> _transitions = [];

    public Guid CustomerId { get; private set; }
    public Guid RestaurantId { get; private set; }
    public OrderStatus Status { get; private set; }
    public PaymentMethod PaymentMethod { get; private set; }
    public Money TotalAmount { get; private set; }
    public Guid? PaymentId { get; private set; }
    public DateTimeOffset PlacedAt { get; private set; }

    public IReadOnlyList<OrderLine> Lines => _lines.AsReadOnly();
    public IReadOnlyList<OrderStateTransition> Transitions => _transitions.AsReadOnly();

    private Order() { TotalAmount = null!; }

    public static Order Place(
        OrderId id,
        Guid customerId,
        Guid restaurantId,
        PaymentMethod paymentMethod,
        IReadOnlyList<(Guid ProductId, string Name, Money UnitPrice, int Qty)> items,
        IClock clock,
        IIdGenerator idGen)
    {
        if (!items.Any()) throw new ArgumentException("Order must have at least one line.", nameof(items));

        var order = new Order
        {
            Id = id,
            CustomerId = customerId,
            RestaurantId = restaurantId,
            Status = OrderStatus.Pending,
            PaymentMethod = paymentMethod,
            PlacedAt = clock.UtcNow,
            TotalAmount = Money.Zero()
        };

        foreach (var (pid, name, price, qty) in items)
            order._lines.Add(new OrderLine(idGen.NewId(), pid, name, price, qty));

        order.TotalAmount = order._lines.Aggregate(Money.Zero(), (acc, l) => acc.Add(l.LineTotal));

        order._transitions.Add(new OrderStateTransition(
            idGen.NewId(), OrderStatus.Pending, OrderStatus.Pending,
            "Order placed", customerId, clock.UtcNow));

        order.RaiseDomainEvent(new OrderPlacedEvent(id, customerId, restaurantId, order.TotalAmount.Amount));
        return order;
    }

    public Result Confirm(Guid actorId, IClock clock, IIdGenerator idGen)
    {
        if (Status != OrderStatus.Pending)
            return Result.Failure($"Cannot confirm order in '{Status}' state.", "invalid-state-transition");
        Transition(OrderStatus.Confirmed, null, actorId, clock, idGen);
        RaiseDomainEvent(new OrderConfirmedEvent(Id));
        return Result.Success();
    }

    public Result StartPreparing(Guid actorId, IClock clock, IIdGenerator idGen)
    {
        if (Status != OrderStatus.Confirmed)
            return Result.Failure($"Cannot start preparing order in '{Status}' state.", "invalid-state-transition");
        Transition(OrderStatus.Preparing, null, actorId, clock, idGen);
        RaiseDomainEvent(new OrderPreparingEvent(Id));
        return Result.Success();
    }

    public Result MarkReady(Guid actorId, IClock clock, IIdGenerator idGen)
    {
        if (Status != OrderStatus.Preparing)
            return Result.Failure($"Cannot mark ready order in '{Status}' state.", "invalid-state-transition");
        Transition(OrderStatus.Ready, null, actorId, clock, idGen);
        RaiseDomainEvent(new OrderReadyEvent(Id, RestaurantId));
        return Result.Success();
    }

    public Result MarkOutForDelivery(Guid actorId, IClock clock, IIdGenerator idGen)
    {
        if (Status != OrderStatus.Ready)
            return Result.Failure($"Cannot mark out-for-delivery order in '{Status}' state.", "invalid-state-transition");
        Transition(OrderStatus.OutForDelivery, null, actorId, clock, idGen);
        RaiseDomainEvent(new OrderOutForDeliveryEvent(Id));
        return Result.Success();
    }

    public Result MarkDelivered(Guid actorId, IClock clock, IIdGenerator idGen)
    {
        if (Status != OrderStatus.OutForDelivery)
            return Result.Failure($"Cannot mark delivered order in '{Status}' state.", "invalid-state-transition");
        Transition(OrderStatus.Delivered, null, actorId, clock, idGen);
        RaiseDomainEvent(new OrderDeliveredEvent(Id));
        return Result.Success();
    }

    public Result Cancel(Guid actorId, string? reason, bool isRestaurant, IClock clock, IIdGenerator idGen)
    {
        var canCancel = isRestaurant
            ? Status is OrderStatus.Pending or OrderStatus.Confirmed or OrderStatus.Preparing
            : Status == OrderStatus.Pending;

        if (!canCancel)
            return Result.Failure($"Cannot cancel order in '{Status}' state.", "invalid-state-transition");

        Transition(OrderStatus.Cancelled, reason, actorId, clock, idGen);
        RaiseDomainEvent(new OrderCancelledEvent(Id, reason));
        return Result.Success();
    }

    public void AssignPayment(Guid paymentId) => PaymentId = paymentId;

    private void Transition(OrderStatus to, string? reason, Guid actorId, IClock clock, IIdGenerator idGen)
    {
        var from = Status;
        Status = to;
        _transitions.Add(new OrderStateTransition(idGen.NewId(), from, to, reason, actorId, clock.UtcNow));
    }
}
