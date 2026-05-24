using RestaurantesApp.Payments.Application.Abstractions;
using RestaurantesApp.Payments.Domain.Enums;

namespace RestaurantesApp.Payments.Infrastructure.Authorizer;

public sealed class AuthorizerConfig : IPaymentAuthorizerConfigurator
{
    private readonly Dictionary<PaymentMethodType, bool> _outcomes = new()
    {
        [PaymentMethodType.Card] = true,
        [PaymentMethodType.DigitalWallet] = true,
        [PaymentMethodType.CashOnDelivery] = true
    };

    private string _declineReason = "Declined by authorizer";

    public void SetOutcome(PaymentMethodType method, bool approve, string? declineReason = null)
    {
        _outcomes[method] = approve;
        if (declineReason is not null) _declineReason = declineReason;
    }

    public (bool IsApproved, string? DeclineReason) GetOutcome(PaymentMethodType method)
    {
        var approved = _outcomes.GetValueOrDefault(method, true);
        return (approved, approved ? null : _declineReason);
    }
}
