using RestaurantesApp.Payments.Domain.Enums;

namespace RestaurantesApp.Payments.Application.Abstractions;

public interface IExternalPaymentAuthorizer
{
    Task<AuthorizationResult> AuthorizeAsync(
        Guid paymentId, decimal amount, string currency,
        PaymentMethodType method, CancellationToken cancellationToken = default);
}

public sealed record AuthorizationResult(bool IsApproved, string? DeclineReason = null);
