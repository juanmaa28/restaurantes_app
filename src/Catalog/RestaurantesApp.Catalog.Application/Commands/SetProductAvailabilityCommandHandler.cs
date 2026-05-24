using MediatR;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Catalog.Application.Abstractions;
using RestaurantesApp.Catalog.Domain.ValueObjects;

namespace RestaurantesApp.Catalog.Application.Commands;

public sealed class SetProductAvailabilityCommandHandler(
    IRestaurantRepository repository,
    ICurrentUserService currentUser) : IRequestHandler<SetProductAvailabilityCommand, Result>
{
    public async Task<Result> Handle(SetProductAvailabilityCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.RestaurantId.HasValue && currentUser.RestaurantId.Value != request.RestaurantId)
            return Result.Failure("You do not have access to this restaurant's catalog.", "access-denied");

        var restaurant = await repository.GetByIdAsync(RestaurantId.From(request.RestaurantId), cancellationToken);
        restaurant.SetProductAvailability(
            MenuId.From(request.MenuId),
            CategoryId.From(request.CategoryId),
            ProductId.From(request.ProductId),
            request.IsAvailable);
        await repository.UpdateAsync(restaurant, cancellationToken);
        return Result.Success();
    }
}
