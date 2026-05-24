using System.Collections.Concurrent;
using RestaurantesApp.BuildingBlocks.Domain;

namespace RestaurantesApp.BuildingBlocks.Infrastructure;

public abstract class InMemoryRepository<TAggregate, TId>
    where TAggregate : AggregateRoot<TId>
    where TId : notnull
{
    protected readonly ConcurrentDictionary<TId, (TAggregate Aggregate, long Version)> Store = new();

    protected long GetVersion(TId id) =>
        Store.TryGetValue(id, out var entry) ? entry.Version : -1;

    protected static KeyNotFoundException NotFound(TId id) =>
        new($"{typeof(TAggregate).Name} {id} not found.");

    public void Reset() => Store.Clear();
}
