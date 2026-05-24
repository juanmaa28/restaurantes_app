using MediatR;
using RestaurantesApp.BuildingBlocks.Application;

namespace RestaurantesApp.Catalog.Application.Commands;

public sealed record AddCategoryCommand(Guid RestaurantId, Guid MenuId, string Name, int DisplayOrder)
    : IRequest<Result<Guid>>;
