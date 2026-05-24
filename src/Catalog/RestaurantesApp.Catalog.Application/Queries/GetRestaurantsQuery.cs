using MediatR;

namespace RestaurantesApp.Catalog.Application.Queries;

public sealed record GetRestaurantsQuery : IRequest<IReadOnlyList<RestaurantSummaryDto>>;

public sealed record RestaurantSummaryDto(Guid Id, string Name, string Address, bool IsActive);
