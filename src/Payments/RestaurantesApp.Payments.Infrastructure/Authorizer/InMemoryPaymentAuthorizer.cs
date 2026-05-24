using RestaurantesApp.Payments.Application.Abstractions;
using RestaurantesApp.Payments.Domain.Enums;

namespace RestaurantesApp.Payments.Infrastructure.Authorizer;

public sealed class InMemoryPaymentAuthorizer(AuthorizerConfig config) : IExternalPaymentAuthorizer
{
    public Task<AuthorizationResult> AuthorizeAsync(
        Guid paymentId, decimal amount, string currency,
        PaymentMethodType method, CancellationToken cancellationToken = default)
    {
        var (isApproved, declineReason) = config.GetOutcome(method);
        return Task.FromResult(new AuthorizationResult(isApproved, declineReason));
    }
}
