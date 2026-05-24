using RestaurantesApp.Delivery.Domain.Aggregates;
using RestaurantesApp.Delivery.Domain.Enums;
using RestaurantesApp.Delivery.Domain.ValueObjects;

namespace RestaurantesApp.Delivery.Application.Abstractions;

public interface ICourierRepository
{
    Task<Courier?> FindByIdAsync(CourierId id, CancellationToken cancellationToken = default);
    Task<Courier> GetByIdAsync(CourierId id, CancellationToken cancellationToken = default);
    Task AddAsync(Courier courier, CancellationToken cancellationToken = default);
    Task UpdateAsync(Courier courier, CancellationToken cancellationToken = default);
    IReadOnlyList<Courier> GetAll();
    IReadOnlyList<Courier> GetByStatus(CourierStatus status);
}
