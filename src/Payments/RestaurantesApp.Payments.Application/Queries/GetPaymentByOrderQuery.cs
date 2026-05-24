using MediatR;
using RestaurantesApp.Payments.Application.Abstractions;

namespace RestaurantesApp.Payments.Application.Queries;

public sealed record GetPaymentByOrderQuery(Guid OrderId) : IRequest<PaymentDto?>;

public sealed class GetPaymentByOrderQueryHandler(IPaymentRepository repository)
    : IRequestHandler<GetPaymentByOrderQuery, PaymentDto?>
{
    public async Task<PaymentDto?> Handle(GetPaymentByOrderQuery request, CancellationToken cancellationToken)
    {
        var payment = await repository.FindByOrderIdAsync(request.OrderId, cancellationToken);
        if (payment is null) return null;

        return new PaymentDto(
            payment.Id.Value, payment.OrderId, payment.CustomerId,
            payment.Amount, payment.Currency,
            payment.Method.ToString(), payment.Status.ToString(),
            payment.DeclineReason, payment.CreatedAt, payment.ProcessedAt);
    }
}
