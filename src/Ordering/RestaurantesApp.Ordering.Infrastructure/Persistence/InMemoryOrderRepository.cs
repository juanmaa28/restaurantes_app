using RestaurantesApp.BuildingBlocks.Infrastructure;
using RestaurantesApp.Ordering.Application.Abstractions;
using RestaurantesApp.Ordering.Domain.Aggregates;
using RestaurantesApp.Ordering.Domain.ValueObjects;

namespace RestaurantesApp.Ordering.Infrastructure.Persistence;

public sealed class InMemoryOrderRepository
    : InMemoryRepository<Order, OrderId>, IOrderRepository
{
    public Task<Order?> FindByIdAsync(OrderId id, CancellationToken cancellationToken = default)
    {
        Store.TryGetValue(id, out var entry);
        return Task.FromResult<Order?>(entry.Aggregate);
    }

    public Task<Order> GetByIdAsync(OrderId id, CancellationToken cancellationToken = default)
    {
        if (!Store.TryGetValue(id, out var entry))
            throw NotFound(id);
        return Task.FromResult(entry.Aggregate);
    }

    public Task AddAsync(Order order, CancellationToken cancellationToken = default)
    {
        if (!Store.TryAdd(order.Id, (order, 0)))
            throw new InvalidOperationException($"Order {order.Id} already exists.");
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Order order, CancellationToken cancellationToken = default)
    {
        if (!Store.TryGetValue(order.Id, out var current))
            throw NotFound(order.Id);
        var updated = (order, current.Version + 1);
        Store.TryUpdate(order.Id, updated, current);
        return Task.CompletedTask;
    }

    public new long GetVersion(OrderId id) => base.GetVersion(id);
}
