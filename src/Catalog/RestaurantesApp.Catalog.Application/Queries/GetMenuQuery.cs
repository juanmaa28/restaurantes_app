using MediatR;

namespace RestaurantesApp.Catalog.Application.Queries;

public sealed record GetMenuQuery(Guid RestaurantId, Guid MenuId) : IRequest<MenuDto?>;

public sealed record MenuDto(
    Guid Id,
    Guid RestaurantId,
    string Name,
    IReadOnlyList<CategoryDto> Categories);

public sealed record CategoryDto(
    Guid Id,
    string Name,
    int DisplayOrder,
    IReadOnlyList<ProductDto> Products);

public sealed record ProductDto(
    Guid Id,
    string Name,
    string Description,
    decimal Price,
    string Currency,
    bool IsAvailable,
    int DisplayOrder);
