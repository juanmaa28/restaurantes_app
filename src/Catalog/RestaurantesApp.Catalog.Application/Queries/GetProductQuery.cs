using MediatR;
using RestaurantesApp.Catalog.Application.Abstractions;
using RestaurantesApp.Catalog.Domain.ValueObjects;

namespace RestaurantesApp.Catalog.Application.Queries;

public sealed record GetProductQuery(Guid RestaurantId, Guid MenuId, Guid CategoryId, Guid ProductId)
    : IRequest<ProductLookupDto?>;

public sealed record ProductLookupDto(Guid Id, string Name, decimal Price, string Currency, bool IsAvailable);

public sealed class GetProductQueryHandler(IRestaurantRepository repository)
    : IRequestHandler<GetProductQuery, ProductLookupDto?>
{
    public async Task<ProductLookupDto?> Handle(GetProductQuery request, CancellationToken cancellationToken)
    {
        var restaurant = await repository.FindByIdAsync(RestaurantId.From(request.RestaurantId), cancellationToken);
        if (restaurant is null) return null;

        var menu = restaurant.Menus.FirstOrDefault(m => m.Id == MenuId.From(request.MenuId));
        if (menu is null) return null;

        var category = menu.Categories.FirstOrDefault(c => c.Id == CategoryId.From(request.CategoryId));
        if (category is null) return null;

        var product = category.Products.FirstOrDefault(p => p.Id == ProductId.From(request.ProductId));
        if (product is null) return null;

        return new ProductLookupDto(
            product.Id.Value, product.Name,
            product.Price.Amount, product.Price.Currency,
            product.IsAvailable);
    }
}
