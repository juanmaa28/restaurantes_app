using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.BuildingBlocks.Domain;
using RestaurantesApp.Payments.Domain.Enums;
using RestaurantesApp.Payments.Domain.Events;
using RestaurantesApp.Payments.Domain.ValueObjects;

namespace RestaurantesApp.Payments.Domain.Aggregates;

public sealed class Payment : AggregateRoot<PaymentId>
{
    public Guid OrderId { get; private set; }
    public Guid CustomerId { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; }
    public PaymentMethodType Method { get; private set; }
    public PaymentStatus Status { get; private set; }
    public string? DeclineReason { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? ProcessedAt { get; private set; }

    private Payment() { Currency = ""; }

    public static Payment Create(PaymentId id, Guid orderId, Guid customerId,
        decimal amount, string currency, PaymentMethodType method, DateTimeOffset now)
    {
        var payment = new Payment
        {
            Id = id,
            OrderId = orderId,
            CustomerId = customerId,
            Amount = amount,
            Currency = currency,
            Method = method,
            Status = method == PaymentMethodType.CashOnDelivery ? PaymentStatus.Pending : PaymentStatus.Pending,
            CreatedAt = now
        };
        payment.RaiseDomainEvent(new PaymentCreatedEvent(id, orderId));
        return payment;
    }

    public Result Approve(DateTimeOffset now)
    {
        if (Status != PaymentStatus.Pending)
            return Result.Failure($"Cannot approve payment in '{Status}' state.", "invalid-payment-state");
        Status = PaymentStatus.Approved;
        ProcessedAt = now;
        RaiseDomainEvent(new PaymentApprovedEvent(Id, OrderId));
        return Result.Success();
    }

    public Result Decline(string reason, DateTimeOffset now)
    {
        if (Status != PaymentStatus.Pending)
            return Result.Failure($"Cannot decline payment in '{Status}' state.", "invalid-payment-state");
        Status = PaymentStatus.Declined;
        DeclineReason = reason;
        ProcessedAt = now;
        RaiseDomainEvent(new PaymentDeclinedEvent(Id, OrderId, reason));
        return Result.Success();
    }

    public Result Refund(DateTimeOffset now)
    {
        if (Status != PaymentStatus.Approved)
            return Result.Failure($"Cannot refund payment in '{Status}' state.", "invalid-payment-state");
        Status = PaymentStatus.Refunded;
        ProcessedAt = now;
        RaiseDomainEvent(new PaymentRefundedEvent(Id, OrderId));
        return Result.Success();
    }
}
