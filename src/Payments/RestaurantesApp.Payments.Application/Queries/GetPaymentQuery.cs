using MediatR;
using RestaurantesApp.Payments.Application.Abstractions;
using RestaurantesApp.Payments.Domain.ValueObjects;

namespace RestaurantesApp.Payments.Application.Queries;

public sealed record GetPaymentQuery(Guid PaymentId) : IRequest<PaymentDto?>;

public sealed record PaymentDto(
    Guid Id,
    Guid OrderId,
    Guid CustomerId,
    decimal Amount,
    string Currency,
    string Method,
    string Status,
    string? DeclineReason,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ProcessedAt);

public sealed class GetPaymentQueryHandler(IPaymentRepository repository)
    : IRequestHandler<GetPaymentQuery, PaymentDto?>
{
    public async Task<PaymentDto?> Handle(GetPaymentQuery request, CancellationToken cancellationToken)
    {
        var payment = await repository.FindByIdAsync(PaymentId.From(request.PaymentId), cancellationToken);
        if (payment is null) return null;

        return new PaymentDto(
            payment.Id.Value, payment.OrderId, payment.CustomerId,
            payment.Amount, payment.Currency,
            payment.Method.ToString(), payment.Status.ToString(),
            payment.DeclineReason, payment.CreatedAt, payment.ProcessedAt);
    }
}
