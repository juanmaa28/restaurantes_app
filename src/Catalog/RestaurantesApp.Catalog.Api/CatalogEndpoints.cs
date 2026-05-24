using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using RestaurantesApp.Catalog.Application.Commands;
using RestaurantesApp.Catalog.Application.Queries;

namespace RestaurantesApp.Catalog.Api;

public static class CatalogEndpoints
{
    public static IEndpointRouteBuilder MapCatalogEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/catalog");

        group.MapPost("/restaurants", async (CreateRestaurantRequest req, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new CreateRestaurantCommand(req.Name, req.Address), ct);
            return result.IsSuccess
                ? Results.Created($"/api/catalog/restaurants/{result.Value}", new { id = result.Value })
                : Results.Problem(result.Error, statusCode: 400);
        }).RequireAuthorization("PlatformAdministrator");

        group.MapGet("/restaurants", async (ISender sender, CancellationToken ct) =>
        {
            var restaurants = await sender.Send(new GetRestaurantsQuery(), ct);
            return Results.Ok(restaurants);
        }).AllowAnonymous();

        group.MapGet("/restaurants/{restaurantId:guid}/menus/{menuId:guid}", async (
            Guid restaurantId, Guid menuId, ISender sender, CancellationToken ct) =>
        {
            var menu = await sender.Send(new GetMenuQuery(restaurantId, menuId), ct);
            return menu is null ? Results.NotFound() : Results.Ok(menu);
        }).AllowAnonymous();

        group.MapGet("/restaurants/{restaurantId:guid}/menus/{menuId:guid}/categories/{categoryId:guid}/products/{productId:guid}", async (
            Guid restaurantId, Guid menuId, Guid categoryId, Guid productId,
            ISender sender, CancellationToken ct) =>
        {
            var product = await sender.Send(new GetProductQuery(restaurantId, menuId, categoryId, productId), ct);
            return product is null ? Results.NotFound() : Results.Ok(product);
        }).AllowAnonymous();

        group.MapPost("/restaurants/{restaurantId:guid}/menus/{menuId:guid}/categories", async (
            Guid restaurantId, Guid menuId, AddCategoryRequest req, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new AddCategoryCommand(restaurantId, menuId, req.Name, req.DisplayOrder), ct);
            if (!result.IsSuccess)
                return result.ErrorCode == "access-denied"
                    ? Results.Problem(result.Error, statusCode: 403)
                    : Results.Problem(result.Error, statusCode: 400);
            return Results.Created($"/api/catalog/restaurants/{restaurantId}/menus/{menuId}/categories/{result.Value}", new { id = result.Value });
        }).RequireAuthorization("RestaurantPersonnel");

        group.MapPost("/restaurants/{restaurantId:guid}/menus/{menuId:guid}/categories/{categoryId:guid}/products", async (
            Guid restaurantId, Guid menuId, Guid categoryId, AddProductRequest req, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new AddProductCommand(
                restaurantId, menuId, categoryId,
                req.Name, req.Description, req.Price, req.Currency ?? "USD", req.DisplayOrder), ct);
            if (!result.IsSuccess)
                return result.ErrorCode == "access-denied"
                    ? Results.Problem(result.Error, statusCode: 403)
                    : Results.Problem(result.Error, statusCode: 400);
            return Results.Created($"/api/catalog/restaurants/{restaurantId}/menus/{menuId}/categories/{categoryId}/products/{result.Value}", new { id = result.Value });
        }).RequireAuthorization("RestaurantPersonnel");

        group.MapPatch("/restaurants/{restaurantId:guid}/menus/{menuId:guid}/categories/{categoryId:guid}/products/{productId:guid}/availability", async (
            Guid restaurantId, Guid menuId, Guid categoryId, Guid productId,
            SetAvailabilityRequest req, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new SetProductAvailabilityCommand(
                restaurantId, menuId, categoryId, productId, req.IsAvailable), ct);
            if (!result.IsSuccess)
                return result.ErrorCode == "access-denied"
                    ? Results.Problem(result.Error, statusCode: 403)
                    : Results.Problem(result.Error, statusCode: 400);
            return Results.NoContent();
        }).RequireAuthorization("RestaurantPersonnel");

        return app;
    }

    private sealed record CreateRestaurantRequest(string Name, string Address);
    private sealed record AddCategoryRequest(string Name, int DisplayOrder);
    private sealed record AddProductRequest(string Name, string Description, decimal Price, string? Currency, int DisplayOrder);
    private sealed record SetAvailabilityRequest(bool IsAvailable);
}
