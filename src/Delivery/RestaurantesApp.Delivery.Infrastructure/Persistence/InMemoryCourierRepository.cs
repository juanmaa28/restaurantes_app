using RestaurantesApp.BuildingBlocks.Infrastructure;
using RestaurantesApp.Delivery.Application.Abstractions;
using RestaurantesApp.Delivery.Domain.Aggregates;
using RestaurantesApp.Delivery.Domain.Enums;
using RestaurantesApp.Delivery.Domain.ValueObjects;

namespace RestaurantesApp.Delivery.Infrastructure.Persistence;

public sealed class InMemoryCourierRepository
    : InMemoryRepository<Courier, CourierId>, ICourierRepository
{
    public Task<Courier?> FindByIdAsync(CourierId id, CancellationToken cancellationToken = default)
    {
        Store.TryGetValue(id, out var entry);
        return Task.FromResult<Courier?>(entry.Aggregate);
    }

    public Task<Courier> GetByIdAsync(CourierId id, CancellationToken cancellationToken = default)
    {
        if (!Store.TryGetValue(id, out var entry))
            throw NotFound(id);
        return Task.FromResult(entry.Aggregate);
    }

    public Task AddAsync(Courier courier, CancellationToken cancellationToken = default)
    {
        if (!Store.TryAdd(courier.Id, (courier, 0)))
            throw new InvalidOperationException($"Courier {courier.Id} already exists.");
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Courier courier, CancellationToken cancellationToken = default)
    {
        if (!Store.TryGetValue(courier.Id, out var current))
            throw NotFound(courier.Id);
        Store.TryUpdate(courier.Id, (courier, current.Version + 1), current);
        return Task.CompletedTask;
    }

    public IReadOnlyList<Courier> GetAll() =>
        Store.Values.Select(e => e.Aggregate).ToList().AsReadOnly();

    public IReadOnlyList<Courier> GetByStatus(CourierStatus status) =>
        Store.Values.Select(e => e.Aggregate).Where(c => c.Status == status).ToList().AsReadOnly();
}
