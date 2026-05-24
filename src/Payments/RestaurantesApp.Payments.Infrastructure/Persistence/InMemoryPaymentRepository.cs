using RestaurantesApp.BuildingBlocks.Infrastructure;
using RestaurantesApp.Payments.Application.Abstractions;
using RestaurantesApp.Payments.Domain.Aggregates;
using RestaurantesApp.Payments.Domain.ValueObjects;

namespace RestaurantesApp.Payments.Infrastructure.Persistence;

public sealed class InMemoryPaymentRepository
    : InMemoryRepository<Payment, PaymentId>, IPaymentRepository
{
    public Task<Payment?> FindByIdAsync(PaymentId id, CancellationToken cancellationToken = default)
    {
        Store.TryGetValue(id, out var entry);
        return Task.FromResult<Payment?>(entry.Aggregate);
    }

    public Task<Payment> GetByIdAsync(PaymentId id, CancellationToken cancellationToken = default)
    {
        if (!Store.TryGetValue(id, out var entry))
            throw NotFound(id);
        return Task.FromResult(entry.Aggregate);
    }

    public Task<Payment?> FindByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var payment = Store.Values
            .Select(e => e.Aggregate)
            .FirstOrDefault(p => p.OrderId == orderId);
        return Task.FromResult<Payment?>(payment);
    }

    public Task AddAsync(Payment payment, CancellationToken cancellationToken = default)
    {
        if (!Store.TryAdd(payment.Id, (payment, 0)))
            throw new InvalidOperationException($"Payment {payment.Id} already exists.");
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Payment payment, CancellationToken cancellationToken = default)
    {
        if (!Store.TryGetValue(payment.Id, out var current))
            throw NotFound(payment.Id);
        var updated = (payment, current.Version + 1);
        Store.TryUpdate(payment.Id, updated, current);
        return Task.CompletedTask;
    }
}
