using MediatR;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Catalog.Application.Abstractions;
using RestaurantesApp.Catalog.Domain.Aggregates;
using RestaurantesApp.Catalog.Domain.ValueObjects;

namespace RestaurantesApp.Catalog.Application.Commands;

public sealed class CreateRestaurantCommandHandler(
    IRestaurantRepository repository,
    IIdGenerator idGenerator) : IRequestHandler<CreateRestaurantCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CreateRestaurantCommand request, CancellationToken cancellationToken)
    {
        var id = RestaurantId.From(idGenerator.NewId());
        var restaurant = Restaurant.Create(id, request.Name, request.Address);
        await repository.AddAsync(restaurant, cancellationToken);
        return Result<Guid>.Success(id.Value);
    }
}
