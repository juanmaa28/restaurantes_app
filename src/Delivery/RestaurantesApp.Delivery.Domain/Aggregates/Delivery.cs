using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.BuildingBlocks.Domain;
using RestaurantesApp.Delivery.Domain.Enums;
using RestaurantesApp.Delivery.Domain.Events;
using RestaurantesApp.Delivery.Domain.ValueObjects;

namespace RestaurantesApp.Delivery.Domain.Aggregates;

public sealed class Delivery : AggregateRoot<DeliveryId>
{
    public Guid OrderId { get; private set; }
    public Guid RestaurantId { get; private set; }
    public DeliveryStatus Status { get; private set; }
    public CourierId? AssignedCourierId { get; private set; }
    public DateTimeOffset QueuedAt { get; private set; }
    public DateTimeOffset? AssignedAt { get; private set; }
    public DateTimeOffset? PickedUpAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }

    private Delivery() { }

    public static Delivery Enqueue(DeliveryId id, Guid orderId, Guid restaurantId, DateTimeOffset now)
    {
        var delivery = new Delivery
        {
            Id = id,
            OrderId = orderId,
            RestaurantId = restaurantId,
            Status = DeliveryStatus.Queued,
            QueuedAt = now
        };
        delivery.RaiseDomainEvent(new DeliveryQueuedDomainEvent(id, orderId));
        return delivery;
    }

    public Result AssignTo(CourierId courierId, DateTimeOffset now)
    {
        if (Status != DeliveryStatus.Queued && Status != DeliveryStatus.ReQueued)
            return Result.Failure($"Cannot assign delivery in '{Status}' state.", "invalid-delivery-state");
        Status = DeliveryStatus.Assigned;
        AssignedCourierId = courierId;
        AssignedAt = now;
        RaiseDomainEvent(new DeliveryAssignedDomainEvent(Id, courierId));
        return Result.Success();
    }

    public Result Reject(string reason, DateTimeOffset now)
    {
        if (Status != DeliveryStatus.Assigned)
            return Result.Failure($"Cannot reject delivery in '{Status}' state.", "invalid-delivery-state");
        Status = DeliveryStatus.ReQueued;
        AssignedCourierId = null;
        AssignedAt = null;
        RaiseDomainEvent(new DeliveryReQueuedDomainEvent(Id, reason));
        return Result.Success();
    }

    public Result MarkPickedUp(DateTimeOffset now)
    {
        if (Status != DeliveryStatus.Assigned)
            return Result.Failure($"Cannot mark picked-up delivery in '{Status}' state.", "invalid-delivery-state");
        Status = DeliveryStatus.PickedUp;
        PickedUpAt = now;
        RaiseDomainEvent(new DeliveryPickedUpDomainEvent(Id, AssignedCourierId!.Value));
        return Result.Success();
    }

    public Result MarkDelivered(DateTimeOffset now)
    {
        if (Status != DeliveryStatus.PickedUp)
            return Result.Failure($"Cannot mark delivered in '{Status}' state.", "invalid-delivery-state");
        Status = DeliveryStatus.Completed;
        CompletedAt = now;
        RaiseDomainEvent(new DeliveryCompletedDomainEvent(Id, AssignedCourierId!.Value));
        return Result.Success();
    }

    public Result Release(string reason, DateTimeOffset now)
    {
        if (Status == DeliveryStatus.Completed || Status == DeliveryStatus.Cancelled)
            return Result.Failure($"Cannot release delivery in '{Status}' state.", "invalid-delivery-state");
        Status = DeliveryStatus.Cancelled;
        RaiseDomainEvent(new DeliveryCancelledDomainEvent(Id, OrderId));
        return Result.Success();
    }
}
