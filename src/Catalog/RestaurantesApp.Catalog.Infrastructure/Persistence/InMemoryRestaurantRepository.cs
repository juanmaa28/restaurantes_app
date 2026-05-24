using RestaurantesApp.BuildingBlocks.Infrastructure;
using RestaurantesApp.Catalog.Application.Abstractions;
using RestaurantesApp.Catalog.Domain.Aggregates;
using RestaurantesApp.Catalog.Domain.ValueObjects;

namespace RestaurantesApp.Catalog.Infrastructure.Persistence;

public sealed class InMemoryRestaurantRepository
    : InMemoryRepository<Restaurant, RestaurantId>, IRestaurantRepository
{
    public Task<Restaurant?> FindByIdAsync(RestaurantId id, CancellationToken cancellationToken = default)
    {
        Store.TryGetValue(id, out var entry);
        return Task.FromResult<Restaurant?>(entry.Aggregate);
    }

    public Task<Restaurant> GetByIdAsync(RestaurantId id, CancellationToken cancellationToken = default)
    {
        if (!Store.TryGetValue(id, out var entry))
            throw NotFound(id);
        return Task.FromResult(entry.Aggregate);
    }

    public Task AddAsync(Restaurant restaurant, CancellationToken cancellationToken = default)
    {
        if (!Store.TryAdd(restaurant.Id, (restaurant, 0)))
            throw new InvalidOperationException($"Restaurant {restaurant.Id} already exists.");
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Restaurant restaurant, CancellationToken cancellationToken = default)
    {
        if (!Store.TryGetValue(restaurant.Id, out var current))
            throw NotFound(restaurant.Id);
        var updated = (restaurant, current.Version + 1);
        Store.TryUpdate(restaurant.Id, updated, current);
        return Task.CompletedTask;
    }

    public IReadOnlyList<Restaurant> GetAll() =>
        Store.Values.Select(e => e.Aggregate).ToList().AsReadOnly();
}
