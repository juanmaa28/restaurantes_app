using RestaurantesApp.Delivery.Domain.Aggregates;

namespace RestaurantesApp.Delivery.Application.Abstractions;

public interface ICourierSelector
{
    Courier? SelectNext(IReadOnlyList<Courier> availableCouriers);
}
