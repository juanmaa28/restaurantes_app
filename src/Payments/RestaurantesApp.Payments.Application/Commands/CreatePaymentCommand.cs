using MediatR;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Payments.Application.Abstractions;
using RestaurantesApp.Payments.Domain.Aggregates;
using RestaurantesApp.Payments.Domain.Enums;
using RestaurantesApp.Payments.Domain.ValueObjects;
using RestaurantesApp.Payments.Application.IntegrationEvents;

namespace RestaurantesApp.Payments.Application.Commands;

public sealed record CreatePaymentCommand(
    Guid OrderId, Guid CustomerId, decimal Amount, string Currency, string PaymentMethod)
    : IRequest<Result<Guid>>;

public sealed class CreatePaymentCommandHandler(
    IPaymentRepository repository,
    IExternalPaymentAuthorizer authorizer,
    IIdGenerator idGenerator,
    IClock clock,
    IIntegrationEventBus eventBus) : IRequestHandler<CreatePaymentCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CreatePaymentCommand request, CancellationToken cancellationToken)
    {
        if (!Enum.TryParse<PaymentMethodType>(request.PaymentMethod, ignoreCase: true, out var method))
            return Result<Guid>.Failure($"Unknown payment method: {request.PaymentMethod}.", "invalid-payment-method");

        var paymentId = PaymentId.From(idGenerator.NewId());
        var payment = Payment.Create(paymentId, request.OrderId, request.CustomerId,
            request.Amount, request.Currency, method, clock.UtcNow);

        await repository.AddAsync(payment, cancellationToken);

        if (method != PaymentMethodType.CashOnDelivery)
        {
            var auth = await authorizer.AuthorizeAsync(paymentId.Value, request.Amount, request.Currency, method, cancellationToken);
            if (auth.IsApproved)
            {
                payment.Approve(clock.UtcNow);
                await repository.UpdateAsync(payment, cancellationToken);
                await eventBus.PublishAsync(new PaymentApprovedIntegrationEvent(
                    idGenerator.NewId(), clock.UtcNow, paymentId.Value, request.OrderId), cancellationToken);
            }
            else
            {
                payment.Decline(auth.DeclineReason ?? "Declined", clock.UtcNow);
                await repository.UpdateAsync(payment, cancellationToken);
                await eventBus.PublishAsync(new PaymentDeclinedIntegrationEvent(
                    idGenerator.NewId(), clock.UtcNow, paymentId.Value, request.OrderId,
                    auth.DeclineReason ?? "Declined"), cancellationToken);
            }
        }

        return Result<Guid>.Success(paymentId.Value);
    }
}
