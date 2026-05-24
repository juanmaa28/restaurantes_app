using MediatR;
using RestaurantesApp.Catalog.Application.Abstractions;

namespace RestaurantesApp.Catalog.Application.Queries;

public sealed class GetRestaurantsQueryHandler(IRestaurantRepository repository)
    : IRequestHandler<GetRestaurantsQuery, IReadOnlyList<RestaurantSummaryDto>>
{
    public Task<IReadOnlyList<RestaurantSummaryDto>> Handle(GetRestaurantsQuery request, CancellationToken cancellationToken)
    {
        var result = repository.GetAll()
            .Select(r => new RestaurantSummaryDto(r.Id.Value, r.Name, r.Address, r.IsActive))
            .ToList()
            .AsReadOnly();
        return Task.FromResult<IReadOnlyList<RestaurantSummaryDto>>(result);
    }
}
