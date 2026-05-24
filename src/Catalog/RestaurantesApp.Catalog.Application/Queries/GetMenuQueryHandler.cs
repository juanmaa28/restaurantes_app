using MediatR;
using RestaurantesApp.Catalog.Application.Abstractions;
using RestaurantesApp.Catalog.Domain.ValueObjects;

namespace RestaurantesApp.Catalog.Application.Queries;

public sealed class GetMenuQueryHandler(IRestaurantRepository repository)
    : IRequestHandler<GetMenuQuery, MenuDto?>
{
    public async Task<MenuDto?> Handle(GetMenuQuery request, CancellationToken cancellationToken)
    {
        var restaurant = await repository.FindByIdAsync(RestaurantId.From(request.RestaurantId), cancellationToken);
        if (restaurant is null) return null;

        var menuId = MenuId.From(request.MenuId);
        var menu = restaurant.Menus.FirstOrDefault(m => m.Id == menuId);
        if (menu is null) return null;

        return new MenuDto(
            menu.Id.Value,
            restaurant.Id.Value,
            menu.Name,
            menu.Categories
                .OrderBy(c => c.DisplayOrder)
                .Select(c => new CategoryDto(
                    c.Id.Value,
                    c.Name,
                    c.DisplayOrder,
                    c.Products
                        .OrderBy(p => p.DisplayOrder)
                        .Select(p => new ProductDto(
                            p.Id.Value, p.Name, p.Description,
                            p.Price.Amount, p.Price.Currency,
                            p.IsAvailable, p.DisplayOrder))
                        .ToList()))
                .ToList());
    }
}
