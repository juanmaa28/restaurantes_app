using FluentAssertions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Payments.Application.Abstractions;
using RestaurantesApp.Payments.Application.Commands;
using RestaurantesApp.Payments.Domain.Aggregates;
using RestaurantesApp.Payments.Domain.Enums;
using RestaurantesApp.Payments.Domain.ValueObjects;
using Xunit;

namespace RestaurantesApp.Payments.Application.Tests;

public class RefundPaymentHandlerTests
{
    private readonly IPaymentRepository _repository = Substitute.For<IPaymentRepository>();
    private readonly IClock _clock = Substitute.For<IClock>();
    private readonly RefundPaymentCommandHandler _handler;

    private static readonly DateTimeOffset Now = DateTimeOffset.UtcNow;

    public RefundPaymentHandlerTests()
    {
        _clock.UtcNow.Returns(Now);
        _handler = new RefundPaymentCommandHandler(_repository, _clock);
    }

    private static Payment CreateApprovedPayment()
    {
        var payment = Payment.Create(
            PaymentId.From(Guid.NewGuid()), Guid.NewGuid(), Guid.NewGuid(),
            20m, "USD", PaymentMethodType.Card, Now);
        payment.Approve(Now);
        return payment;
    }

    [Fact]
    public async Task Handle_ApprovedPayment_Refunds()
    {
        var payment = CreateApprovedPayment();
        _repository.GetByIdAsync(Arg.Any<PaymentId>(), Arg.Any<CancellationToken>())
            .Returns(payment);

        var result = await _handler.Handle(new RefundPaymentCommand(payment.Id.Value), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        payment.Status.Should().Be(PaymentStatus.Refunded);
        await _repository.Received(1).UpdateAsync(payment, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_PendingPayment_ReturnsFailure()
    {
        var payment = Payment.Create(
            PaymentId.From(Guid.NewGuid()), Guid.NewGuid(), Guid.NewGuid(),
            20m, "USD", PaymentMethodType.Card, Now);
        _repository.GetByIdAsync(Arg.Any<PaymentId>(), Arg.Any<CancellationToken>())
            .Returns(payment);

        var result = await _handler.Handle(new RefundPaymentCommand(payment.Id.Value), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        await _repository.DidNotReceive().UpdateAsync(Arg.Any<Payment>(), Arg.Any<CancellationToken>());
    }
}
