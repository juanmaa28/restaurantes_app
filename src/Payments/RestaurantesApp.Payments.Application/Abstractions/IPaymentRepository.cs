using RestaurantesApp.Payments.Domain.Aggregates;
using RestaurantesApp.Payments.Domain.ValueObjects;

namespace RestaurantesApp.Payments.Application.Abstractions;

public interface IPaymentRepository
{
    Task<Payment?> FindByIdAsync(PaymentId id, CancellationToken cancellationToken = default);
    Task<Payment> GetByIdAsync(PaymentId id, CancellationToken cancellationToken = default);
    Task<Payment?> FindByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task AddAsync(Payment payment, CancellationToken cancellationToken = default);
    Task UpdateAsync(Payment payment, CancellationToken cancellationToken = default);
}
