using RestaurantesApp.Delivery.Domain.Enums;
using RestaurantesApp.Delivery.Domain.ValueObjects;

namespace RestaurantesApp.Delivery.Application.Abstractions;

public interface IDeliveryRepository
{
    Task<Domain.Aggregates.Delivery?> FindByIdAsync(DeliveryId id, CancellationToken cancellationToken = default);
    Task<Domain.Aggregates.Delivery> GetByIdAsync(DeliveryId id, CancellationToken cancellationToken = default);
    Task<Domain.Aggregates.Delivery?> FindByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task AddAsync(Domain.Aggregates.Delivery delivery, CancellationToken cancellationToken = default);
    Task UpdateAsync(Domain.Aggregates.Delivery delivery, CancellationToken cancellationToken = default);
    IReadOnlyList<Domain.Aggregates.Delivery> GetByStatus(DeliveryStatus status);
}
