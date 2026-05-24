using FluentAssertions;
using RestaurantesApp.Payments.Domain.Aggregates;
using RestaurantesApp.Payments.Domain.Enums;
using RestaurantesApp.Payments.Domain.ValueObjects;
using Xunit;

namespace RestaurantesApp.Payments.Domain.Tests;

public class PaymentTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.UtcNow;

    private static Payment CreatePending(PaymentMethodType method = PaymentMethodType.Card) =>
        Payment.Create(
            PaymentId.From(Guid.NewGuid()), Guid.NewGuid(), Guid.NewGuid(),
            10.00m, "USD", method, Now);

    [Fact]
    public void Create_ProducesPaymentInPendingState()
    {
        var payment = CreatePending();
        payment.Status.Should().Be(PaymentStatus.Pending);
        payment.DomainEvents.Should().ContainSingle();
    }

    [Fact]
    public void Approve_FromPending_Succeeds()
    {
        var payment = CreatePending();
        var result = payment.Approve(Now);
        result.IsSuccess.Should().BeTrue();
        payment.Status.Should().Be(PaymentStatus.Approved);
    }

    [Fact]
    public void Approve_FromDeclined_Fails()
    {
        var payment = CreatePending();
        payment.Decline("Insufficient funds", Now);
        var result = payment.Approve(Now);
        result.IsSuccess.Should().BeFalse();
        payment.Status.Should().Be(PaymentStatus.Declined);
    }

    [Fact]
    public void Decline_FromPending_Succeeds()
    {
        var payment = CreatePending();
        var result = payment.Decline("Card declined", Now);
        result.IsSuccess.Should().BeTrue();
        payment.Status.Should().Be(PaymentStatus.Declined);
        payment.DeclineReason.Should().Be("Card declined");
    }

    [Fact]
    public void Decline_FromApproved_Fails()
    {
        var payment = CreatePending();
        payment.Approve(Now);
        var result = payment.Decline("Too late", Now);
        result.IsSuccess.Should().BeFalse();
        payment.Status.Should().Be(PaymentStatus.Approved);
    }

    [Fact]
    public void Refund_FromApproved_Succeeds()
    {
        var payment = CreatePending();
        payment.Approve(Now);
        var result = payment.Refund(Now);
        result.IsSuccess.Should().BeTrue();
        payment.Status.Should().Be(PaymentStatus.Refunded);
    }

    [Fact]
    public void Refund_FromPending_Fails()
    {
        var payment = CreatePending();
        var result = payment.Refund(Now);
        result.IsSuccess.Should().BeFalse();
        payment.Status.Should().Be(PaymentStatus.Pending);
    }

    [Fact]
    public void Refund_FromDeclined_Fails()
    {
        var payment = CreatePending();
        payment.Decline("Declined", Now);
        var result = payment.Refund(Now);
        result.IsSuccess.Should().BeFalse();
        payment.Status.Should().Be(PaymentStatus.Declined);
    }

    [Fact]
    public void CashOnDelivery_StartsAsPending()
    {
        var payment = CreatePending(PaymentMethodType.CashOnDelivery);
        payment.Status.Should().Be(PaymentStatus.Pending);
        payment.Method.Should().Be(PaymentMethodType.CashOnDelivery);
    }
}
