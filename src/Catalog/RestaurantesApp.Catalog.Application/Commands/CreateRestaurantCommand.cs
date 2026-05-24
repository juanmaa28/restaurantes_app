using MediatR;
using RestaurantesApp.BuildingBlocks.Application;

namespace RestaurantesApp.Catalog.Application.Commands;

public sealed record CreateRestaurantCommand(string Name, string Address) : IRequest<Result<Guid>>;
