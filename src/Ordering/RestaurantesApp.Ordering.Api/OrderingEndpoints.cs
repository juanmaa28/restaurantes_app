using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using RestaurantesApp.Ordering.Application.Commands;
using RestaurantesApp.Ordering.Application.Queries;

namespace RestaurantesApp.Ordering.Api;

public static class OrderingEndpoints
{
    public static IEndpointRouteBuilder MapOrderingEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/orders");

        group.MapPost("/", async (PlaceOrderRequest req, ISender sender, CancellationToken ct) =>
        {
            var command = new PlaceOrderCommand(
                req.RestaurantId, req.MenuId, req.PaymentMethod,
                req.Lines.Select(l => new OrderLineRequest(l.ProductId, l.CategoryId, l.Quantity)).ToList());
            var result = await sender.Send(command, ct);
            return result.IsSuccess
                ? Results.Created($"/api/orders/{result.Value}", new { id = result.Value })
                : Results.Problem(result.Error, statusCode: 400);
        }).RequireAuthorization("Customer");

        group.MapGet("/{orderId:guid}", async (Guid orderId, ISender sender, CancellationToken ct) =>
        {
            var order = await sender.Send(new GetOrderQuery(orderId), ct);
            return order is null ? Results.NotFound() : Results.Ok(order);
        }).RequireAuthorization();

        group.MapGet("/{orderId:guid}/history", async (Guid orderId, ISender sender, CancellationToken ct) =>
        {
            var history = await sender.Send(new GetOrderHistoryQuery(orderId), ct);
            return history is null ? Results.NotFound() : Results.Ok(history);
        }).RequireAuthorization();

        group.MapPost("/{orderId:guid}/confirm", async (Guid orderId, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new ConfirmOrderCommand(orderId), ct);
            return result.IsSuccess ? Results.NoContent() : Results.Problem(result.Error, statusCode: 409);
        }).RequireAuthorization("RestaurantPersonnel");

        group.MapPost("/{orderId:guid}/start-preparing", async (Guid orderId, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new StartPreparingOrderCommand(orderId), ct);
            return result.IsSuccess ? Results.NoContent() : Results.Problem(result.Error, statusCode: 409);
        }).RequireAuthorization("RestaurantPersonnel");

        group.MapPost("/{orderId:guid}/mark-ready", async (Guid orderId, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new MarkOrderReadyCommand(orderId), ct);
            return result.IsSuccess ? Results.NoContent() : Results.Problem(result.Error, statusCode: 409);
        }).RequireAuthorization("RestaurantPersonnel");

        group.MapPost("/{orderId:guid}/cancel", async (Guid orderId, CancelRequest? req, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new CancelOrderCommand(orderId, req?.Reason), ct);
            return result.IsSuccess ? Results.NoContent() : Results.Problem(result.Error, statusCode: 409);
        }).RequireAuthorization();

        return app;
    }

    private sealed record PlaceOrderRequest(
        Guid RestaurantId,
        Guid MenuId,
        string PaymentMethod,
        IReadOnlyList<LineRequest> Lines);

    private sealed record LineRequest(Guid ProductId, Guid CategoryId, int Quantity);
    private sealed record CancelRequest(string? Reason);
}
