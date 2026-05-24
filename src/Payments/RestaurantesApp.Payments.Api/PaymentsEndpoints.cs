using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using RestaurantesApp.Payments.Application.Abstractions;
using RestaurantesApp.Payments.Application.Commands;
using RestaurantesApp.Payments.Application.Queries;
using RestaurantesApp.Payments.Domain.Enums;

namespace RestaurantesApp.Payments.Api;

public static class PaymentsEndpoints
{
    public static IEndpointRouteBuilder MapPaymentsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/payments");

        group.MapGet("/{paymentId:guid}", async (Guid paymentId, ISender sender, CancellationToken ct) =>
        {
            var dto = await sender.Send(new GetPaymentQuery(paymentId), ct);
            return dto is null ? Results.NotFound() : Results.Ok(dto);
        }).RequireAuthorization();

        group.MapGet("/by-order/{orderId:guid}", async (Guid orderId, ISender sender, CancellationToken ct) =>
        {
            var dto = await sender.Send(new GetPaymentByOrderQuery(orderId), ct);
            return dto is null ? Results.NotFound() : Results.Ok(dto);
        }).RequireAuthorization();

        group.MapPost("/{paymentId:guid}/refund", async (Guid paymentId, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new RefundPaymentCommand(paymentId), ct);
            return result.IsSuccess ? Results.NoContent() : Results.Problem(result.Error, statusCode: 400);
        }).RequireAuthorization("RestaurantPersonnel");

        // Dev-only endpoint: configure the in-memory authorizer outcome per payment method
        app.MapPost("/__dev/payments/authorizer/configure", (
            ConfigureAuthorizerRequest req,
            IPaymentAuthorizerConfigurator configurator) =>
        {
            if (!Enum.TryParse<PaymentMethodType>(req.PaymentMethod, ignoreCase: true, out var method))
                return Results.Problem($"Unknown payment method: {req.PaymentMethod}", statusCode: 400);

            configurator.SetOutcome(method, req.Approve, req.DeclineReason);
            return Results.Ok(new { configured = true, method = method.ToString(), approve = req.Approve });
        });

        return app;
    }

    private sealed record ConfigureAuthorizerRequest(string PaymentMethod, bool Approve, string? DeclineReason);
}
