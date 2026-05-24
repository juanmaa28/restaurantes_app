using MediatR;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Catalog.Application.Abstractions;
using RestaurantesApp.Catalog.Domain.ValueObjects;

namespace RestaurantesApp.Catalog.Application.Commands;

public sealed class AddProductCommandHandler(
    IRestaurantRepository repository,
    ICurrentUserService currentUser,
    IIdGenerator idGenerator) : IRequestHandler<AddProductCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(AddProductCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.RestaurantId.HasValue && currentUser.RestaurantId.Value != request.RestaurantId)
            return Result<Guid>.Failure("You do not have access to this restaurant's catalog.", "access-denied");

        var restaurant = await repository.GetByIdAsync(RestaurantId.From(request.RestaurantId), cancellationToken);
        var productId = ProductId.From(idGenerator.NewId());
        var price = Money.Of(request.Price, request.Currency);
        restaurant.AddProduct(
            MenuId.From(request.MenuId),
            CategoryId.From(request.CategoryId),
            productId,
            request.Name,
            request.Description,
            price,
            request.DisplayOrder);
        await repository.UpdateAsync(restaurant, cancellationToken);
        return Result<Guid>.Success(productId.Value);
    }
}
