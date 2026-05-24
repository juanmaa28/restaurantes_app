using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.BuildingBlocks.Domain;
using RestaurantesApp.Delivery.Domain.Enums;
using RestaurantesApp.Delivery.Domain.Events;
using RestaurantesApp.Delivery.Domain.ValueObjects;

namespace RestaurantesApp.Delivery.Domain.Aggregates;

public sealed class Courier : AggregateRoot<CourierId>
{
    public string Name { get; private set; }
    public string Phone { get; private set; }
    public CourierStatus Status { get; private set; }
    public DeliveryId? CurrentDeliveryId { get; private set; }
    public DateTimeOffset RegisteredAt { get; private set; }
    public DateTimeOffset? StatusChangedAt { get; private set; }

    private Courier() { Name = ""; Phone = ""; }

    public static Courier Register(CourierId id, string name, string phone, DateTimeOffset now)
    {
        var courier = new Courier
        {
            Id = id,
            Name = name,
            Phone = phone,
            Status = CourierStatus.OffDuty,
            RegisteredAt = now
        };
        courier.RaiseDomainEvent(new CourierRegisteredDomainEvent(id, name));
        return courier;
    }

    public Result GoAvailable(DateTimeOffset now)
    {
        if (Status == CourierStatus.Assigned || Status == CourierStatus.Busy)
            return Result.Failure($"Courier cannot go available from '{Status}' state.", "invalid-courier-state");
        Status = CourierStatus.Available;
        StatusChangedAt = now;
        RaiseDomainEvent(new CourierBecameAvailableDomainEvent(Id));
        return Result.Success();
    }

    public Result GoOffDuty(DateTimeOffset now)
    {
        if (Status == CourierStatus.Assigned || Status == CourierStatus.Busy)
            return Result.Failure($"Courier cannot go off-duty from '{Status}' state.", "invalid-courier-state");
        Status = CourierStatus.OffDuty;
        StatusChangedAt = now;
        RaiseDomainEvent(new CourierWentOffDutyDomainEvent(Id));
        return Result.Success();
    }

    public Result AssignTo(DeliveryId deliveryId, DateTimeOffset now)
    {
        if (Status != CourierStatus.Available)
            return Result.Failure($"Courier must be Available to be assigned (current: '{Status}').", "invalid-courier-state");
        Status = CourierStatus.Assigned;
        CurrentDeliveryId = deliveryId;
        StatusChangedAt = now;
        return Result.Success();
    }

    public Result MarkBusy(DateTimeOffset now)
    {
        if (Status != CourierStatus.Assigned)
            return Result.Failure($"Courier must be Assigned to mark busy (current: '{Status}').", "invalid-courier-state");
        Status = CourierStatus.Busy;
        StatusChangedAt = now;
        return Result.Success();
    }

    public Result Release(DateTimeOffset now)
    {
        if (Status != CourierStatus.Assigned && Status != CourierStatus.Busy)
            return Result.Failure($"Courier cannot be released from '{Status}' state.", "invalid-courier-state");
        Status = CourierStatus.Available;
        CurrentDeliveryId = null;
        StatusChangedAt = now;
        return Result.Success();
    }
}
