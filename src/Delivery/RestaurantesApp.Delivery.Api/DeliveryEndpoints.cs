using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using RestaurantesApp.Delivery.Application.Couriers.Commands;
using RestaurantesApp.Delivery.Application.Couriers.Queries;
using RestaurantesApp.Delivery.Application.Deliveries.Commands;
using RestaurantesApp.Delivery.Application.Deliveries.Queries;

namespace RestaurantesApp.Delivery.Api;

public static class DeliveryEndpoints
{
    public static IEndpointRouteBuilder MapDeliveryEndpoints(this IEndpointRouteBuilder app)
    {
        var couriers = app.MapGroup("/api/couriers");
        var deliveries = app.MapGroup("/api/deliveries");

        // Courier endpoints
        couriers.MapPost("/", async (RegisterCourierRequest req, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new RegisterCourierCommand(req.Name, req.Phone), ct);
            return result.IsSuccess
                ? Results.Created($"/api/couriers/{result.Value}", new { id = result.Value })
                : Results.Problem(result.Error, statusCode: 400);
        }).RequireAuthorization("PlatformAdministrator");

        couriers.MapGet("/{courierId:guid}", async (Guid courierId, ISender sender, CancellationToken ct) =>
        {
            var dto = await sender.Send(new GetCourierQuery(courierId), ct);
            return dto is null ? Results.NotFound() : Results.Ok(dto);
        }).RequireAuthorization();

        couriers.MapPatch("/{courierId:guid}/status", async (
            Guid courierId, ChangeCourierStatusRequest req, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new ChangeCourierStatusCommand(courierId, req.Status), ct);
            return result.IsSuccess ? Results.NoContent() : Results.Problem(result.Error, statusCode: 400);
        }).RequireAuthorization();

        // Delivery endpoints
        deliveries.MapGet("/", async (ISender sender, CancellationToken ct) =>
        {
            var list = await sender.Send(new ListQueuedDeliveriesQuery(), ct);
            return Results.Ok(list);
        }).RequireAuthorization();

        deliveries.MapGet("/{deliveryId:guid}", async (Guid deliveryId, ISender sender, CancellationToken ct) =>
        {
            var dto = await sender.Send(new GetDeliveryQuery(deliveryId), ct);
            return dto is null ? Results.NotFound() : Results.Ok(dto);
        }).RequireAuthorization();

        deliveries.MapPost("/{deliveryId:guid}/accept", async (
            Guid deliveryId, AcceptAssignmentRequest req, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new AcceptAssignmentCommand(deliveryId, req.CourierId), ct);
            if (!result.IsSuccess)
                return result.ErrorCode == "access-denied"
                    ? Results.Problem(result.Error, statusCode: 403)
                    : Results.Problem(result.Error, statusCode: 409);
            return Results.NoContent();
        }).RequireAuthorization("Courier");

        deliveries.MapPost("/{deliveryId:guid}/reject", async (
            Guid deliveryId, RejectAssignmentRequest req, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new RejectAssignmentCommand(deliveryId, req.CourierId, req.Reason), ct);
            if (!result.IsSuccess)
                return result.ErrorCode == "access-denied"
                    ? Results.Problem(result.Error, statusCode: 403)
                    : Results.Problem(result.Error, statusCode: 409);
            return Results.NoContent();
        }).RequireAuthorization("Courier");

        deliveries.MapPost("/{deliveryId:guid}/picked-up", async (Guid deliveryId, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new MarkPickedUpCommand(deliveryId), ct);
            return result.IsSuccess ? Results.NoContent() : Results.Problem(result.Error, statusCode: 409);
        }).RequireAuthorization("Courier");

        deliveries.MapPost("/{deliveryId:guid}/delivered", async (Guid deliveryId, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new MarkDeliveredCommand(deliveryId), ct);
            return result.IsSuccess ? Results.NoContent() : Results.Problem(result.Error, statusCode: 409);
        }).RequireAuthorization("Courier");

        return app;
    }

    private sealed record RegisterCourierRequest(string Name, string Phone);
    private sealed record ChangeCourierStatusRequest(string Status);
    private sealed record AcceptAssignmentRequest(Guid CourierId);
    private sealed record RejectAssignmentRequest(Guid CourierId, string Reason);
}
