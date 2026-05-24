using RestaurantesApp.Delivery.Application.Abstractions;
using RestaurantesApp.Delivery.Domain.Aggregates;
using RestaurantesApp.Delivery.Domain.Enums;

namespace RestaurantesApp.Delivery.Infrastructure.Routing;

public sealed class FifoCourierSelector : ICourierSelector
{
    public Courier? SelectNext(IReadOnlyList<Courier> availableCouriers) =>
        availableCouriers
            .Where(c => c.Status == CourierStatus.Available)
            .OrderBy(c => c.StatusChangedAt)
            .FirstOrDefault();
}
