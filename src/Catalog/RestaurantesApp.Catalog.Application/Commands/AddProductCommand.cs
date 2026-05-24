using MediatR;
using RestaurantesApp.BuildingBlocks.Application;

namespace RestaurantesApp.Catalog.Application.Commands;

public sealed record AddProductCommand(
    Guid RestaurantId,
    Guid MenuId,
    Guid CategoryId,
    string Name,
    string Description,
    decimal Price,
    string Currency,
    int DisplayOrder) : IRequest<Result<Guid>>;
