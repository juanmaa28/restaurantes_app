namespace RestaurantesApp.Ordering.Application.Abstractions;

public interface ICatalogClient
{
    Task<ProductInfo?> GetProductAsync(Guid restaurantId, Guid menuId, Guid categoryId, Guid productId, CancellationToken cancellationToken = default);
}

public sealed record ProductInfo(Guid Id, string Name, decimal Price, string Currency, bool IsAvailable);
