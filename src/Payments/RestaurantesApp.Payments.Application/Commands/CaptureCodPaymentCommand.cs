using MediatR;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Payments.Application.Abstractions;
using RestaurantesApp.Payments.Domain.Enums;

namespace RestaurantesApp.Payments.Application.Commands;

public sealed record CaptureCodPaymentCommand(Guid OrderId) : IRequest<Result>;

public sealed class CaptureCodPaymentCommandHandler(
    IPaymentRepository repository,
    IClock clock) : IRequestHandler<CaptureCodPaymentCommand, Result>
{
    public async Task<Result> Handle(CaptureCodPaymentCommand request, CancellationToken cancellationToken)
    {
        var payment = await repository.FindByOrderIdAsync(request.OrderId, cancellationToken);
        if (payment is null) return Result.Success();
        if (payment.Method != PaymentMethodType.CashOnDelivery) return Result.Success();
        if (payment.Status != PaymentStatus.Pending) return Result.Success();

        var result = payment.Approve(clock.UtcNow);
        if (result.IsSuccess)
            await repository.UpdateAsync(payment, cancellationToken);

        return result;
    }
}
