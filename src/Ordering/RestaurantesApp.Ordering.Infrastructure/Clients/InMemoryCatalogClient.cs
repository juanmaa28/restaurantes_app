using RestaurantesApp.Catalog.Application.Abstractions;
using RestaurantesApp.Catalog.Domain.ValueObjects;
using RestaurantesApp.Ordering.Application.Abstractions;

namespace RestaurantesApp.Ordering.Infrastructure.Clients;

public sealed class InMemoryCatalogClient(IRestaurantRepository restaurantRepository) : ICatalogClient
{
    public Task<ProductInfo?> GetProductAsync(
        Guid restaurantId, Guid menuId, Guid categoryId, Guid productId,
        CancellationToken cancellationToken = default)
    {
        var restaurant = restaurantRepository.GetAll()
            .FirstOrDefault(r => r.Id == RestaurantId.From(restaurantId));
        if (restaurant is null) return Task.FromResult<ProductInfo?>(null);

        var menu = restaurant.Menus.FirstOrDefault(m => m.Id == MenuId.From(menuId));
        if (menu is null) return Task.FromResult<ProductInfo?>(null);

        var category = menu.Categories.FirstOrDefault(c => c.Id == CategoryId.From(categoryId));
        if (category is null) return Task.FromResult<ProductInfo?>(null);

        var product = category.Products.FirstOrDefault(p => p.Id == ProductId.From(productId));
        if (product is null) return Task.FromResult<ProductInfo?>(null);

        return Task.FromResult<ProductInfo?>(new ProductInfo(
            product.Id.Value, product.Name, product.Price.Amount, product.Price.Currency, product.IsAvailable));
    }
}
