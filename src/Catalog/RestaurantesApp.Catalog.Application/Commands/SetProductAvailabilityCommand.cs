using MediatR;
using RestaurantesApp.BuildingBlocks.Application;

namespace RestaurantesApp.Catalog.Application.Commands;

public sealed record SetProductAvailabilityCommand(
    Guid RestaurantId, Guid MenuId, Guid CategoryId, Guid ProductId, bool IsAvailable)
    : IRequest<Result>;
