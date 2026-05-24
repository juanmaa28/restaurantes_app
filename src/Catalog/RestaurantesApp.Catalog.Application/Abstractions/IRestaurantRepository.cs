using RestaurantesApp.Catalog.Domain.Aggregates;
using RestaurantesApp.Catalog.Domain.ValueObjects;

namespace RestaurantesApp.Catalog.Application.Abstractions;

public interface IRestaurantRepository
{
    Task<Restaurant?> FindByIdAsync(RestaurantId id, CancellationToken cancellationToken = default);
    Task<Restaurant> GetByIdAsync(RestaurantId id, CancellationToken cancellationToken = default);
    Task AddAsync(Restaurant restaurant, CancellationToken cancellationToken = default);
    Task UpdateAsync(Restaurant restaurant, CancellationToken cancellationToken = default);
    IReadOnlyList<Restaurant> GetAll();
}
