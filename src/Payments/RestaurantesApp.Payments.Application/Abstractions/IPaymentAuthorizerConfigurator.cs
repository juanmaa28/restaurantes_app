using RestaurantesApp.Payments.Domain.Enums;

namespace RestaurantesApp.Payments.Application.Abstractions;

public interface IPaymentAuthorizerConfigurator
{
    void SetOutcome(PaymentMethodType method, bool approve, string? declineReason = null);
}
