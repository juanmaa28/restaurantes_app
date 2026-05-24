using MediatR;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Payments.Application.Abstractions;
using RestaurantesApp.Payments.Domain.ValueObjects;

namespace RestaurantesApp.Payments.Application.Commands;

public sealed record RefundPaymentCommand(Guid PaymentId) : IRequest<Result>;

public sealed class RefundPaymentCommandHandler(
    IPaymentRepository repository,
    IClock clock) : IRequestHandler<RefundPaymentCommand, Result>
{
    public async Task<Result> Handle(RefundPaymentCommand request, CancellationToken cancellationToken)
    {
        var payment = await repository.GetByIdAsync(PaymentId.From(request.PaymentId), cancellationToken);
        var result = payment.Refund(clock.UtcNow);
        if (result.IsSuccess) await repository.UpdateAsync(payment, cancellationToken);
        return result;
    }
}
