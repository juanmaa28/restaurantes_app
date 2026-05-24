using RestaurantesApp.BuildingBlocks.Infrastructure;
using RestaurantesApp.Delivery.Application.Abstractions;
using RestaurantesApp.Delivery.Domain.Enums;
using RestaurantesApp.Delivery.Domain.ValueObjects;

namespace RestaurantesApp.Delivery.Infrastructure.Persistence;

public sealed class InMemoryDeliveryRepository
    : InMemoryRepository<Domain.Aggregates.Delivery, DeliveryId>, IDeliveryRepository
{
    public Task<Domain.Aggregates.Delivery?> FindByIdAsync(DeliveryId id, CancellationToken cancellationToken = default)
    {
        Store.TryGetValue(id, out var entry);
        return Task.FromResult<Domain.Aggregates.Delivery?>(entry.Aggregate);
    }

    public Task<Domain.Aggregates.Delivery> GetByIdAsync(DeliveryId id, CancellationToken cancellationToken = default)
    {
        if (!Store.TryGetValue(id, out var entry))
            throw NotFound(id);
        return Task.FromResult(entry.Aggregate);
    }

    public Task<Domain.Aggregates.Delivery?> FindByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var delivery = Store.Values.Select(e => e.Aggregate).FirstOrDefault(d => d.OrderId == orderId);
        return Task.FromResult<Domain.Aggregates.Delivery?>(delivery);
    }

    public Task AddAsync(Domain.Aggregates.Delivery delivery, CancellationToken cancellationToken = default)
    {
        if (!Store.TryAdd(delivery.Id, (delivery, 0)))
            throw new InvalidOperationException($"Delivery {delivery.Id} already exists.");
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Domain.Aggregates.Delivery delivery, CancellationToken cancellationToken = default)
    {
        if (!Store.TryGetValue(delivery.Id, out var current))
            throw NotFound(delivery.Id);
        Store.TryUpdate(delivery.Id, (delivery, current.Version + 1), current);
        return Task.CompletedTask;
    }

    public IReadOnlyList<Domain.Aggregates.Delivery> GetByStatus(DeliveryStatus status) =>
        Store.Values.Select(e => e.Aggregate).Where(d => d.Status == status).ToList().AsReadOnly();
}
