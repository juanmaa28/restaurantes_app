using MediatR;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Catalog.Application.Abstractions;
using RestaurantesApp.Catalog.Domain.ValueObjects;

namespace RestaurantesApp.Catalog.Application.Commands;

public sealed class AddCategoryCommandHandler(
    IRestaurantRepository repository,
    ICurrentUserService currentUser,
    IIdGenerator idGenerator) : IRequestHandler<AddCategoryCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(AddCategoryCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.RestaurantId.HasValue && currentUser.RestaurantId.Value != request.RestaurantId)
            return Result<Guid>.Failure("You do not have access to this restaurant's catalog.", "access-denied");

        var restaurant = await repository.GetByIdAsync(RestaurantId.From(request.RestaurantId), cancellationToken);
        var menuId = MenuId.From(request.MenuId);

        if (restaurant.Menus.All(m => m.Id != menuId))
            restaurant.AddMenu(menuId, "Menu");

        var categoryId = CategoryId.From(idGenerator.NewId());
        restaurant.AddCategory(menuId, categoryId, request.Name, request.DisplayOrder);
        await repository.UpdateAsync(restaurant, cancellationToken);
        return Result<Guid>.Success(categoryId.Value);
    }
}
