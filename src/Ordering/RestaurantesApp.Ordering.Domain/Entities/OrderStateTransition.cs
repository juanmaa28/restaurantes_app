using RestaurantesApp.BuildingBlocks.Domain;
using RestaurantesApp.Ordering.Domain.Enums;

namespace RestaurantesApp.Ordering.Domain.Entities;

public sealed class OrderStateTransition : Entity<Guid>
{
    public OrderStatus From { get; }
    public OrderStatus To { get; }
    public string? Reason { get; }
    public Guid TriggeredByUserId { get; }
    public DateTimeOffset At { get; }

    internal OrderStateTransition(Guid id, OrderStatus from, OrderStatus to,
        string? reason, Guid triggeredByUserId, DateTimeOffset at) : base(id)
    {
        From = from;
        To = to;
        Reason = reason;
        TriggeredByUserId = triggeredByUserId;
        At = at;
    }
}
