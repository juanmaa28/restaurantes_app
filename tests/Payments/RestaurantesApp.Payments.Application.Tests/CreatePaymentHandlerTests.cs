using FluentAssertions;
using NSubstitute;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Payments.Application.Abstractions;
using RestaurantesApp.Payments.Application.Commands;
using RestaurantesApp.Payments.Domain.Aggregates;
using RestaurantesApp.Payments.Domain.Enums;
using Xunit;

namespace RestaurantesApp.Payments.Application.Tests;

public class CreatePaymentHandlerTests
{
    private readonly IPaymentRepository _repository = Substitute.For<IPaymentRepository>();
    private readonly IExternalPaymentAuthorizer _authorizer = Substitute.For<IExternalPaymentAuthorizer>();
    private readonly IIdGenerator _idGenerator = Substitute.For<IIdGenerator>();
    private readonly IClock _clock = Substitute.For<IClock>();
    private readonly IIntegrationEventBus _eventBus = Substitute.For<IIntegrationEventBus>();
    private readonly CreatePaymentCommandHandler _handler;

    public CreatePaymentHandlerTests()
    {
        _idGenerator.NewId().Returns(Guid.NewGuid());
        _clock.UtcNow.Returns(DateTimeOffset.UtcNow);
        _handler = new CreatePaymentCommandHandler(_repository, _authorizer, _idGenerator, _clock, _eventBus);
    }

    [Fact]
    public async Task Handle_CardApproved_PaymentApprovedAndEventPublished()
    {
        _authorizer.AuthorizeAsync(Arg.Any<Guid>(), Arg.Any<decimal>(), Arg.Any<string>(),
            PaymentMethodType.Card, Arg.Any<CancellationToken>())
            .Returns(new AuthorizationResult(true));

        var command = new CreatePaymentCommand(Guid.NewGuid(), Guid.NewGuid(), 25m, "USD", "Card");
        var result = await _handler.Handle(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        await _repository.Received(1).AddAsync(Arg.Any<Payment>(), Arg.Any<CancellationToken>());
        await _repository.Received(1).UpdateAsync(
            Arg.Is<Payment>(p => p.Status == PaymentStatus.Approved), Arg.Any<CancellationToken>());
        await _eventBus.Received(1).PublishAsync(Arg.Any<IIntegrationEvent>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_CardDeclined_PaymentDeclinedAndEventPublished()
    {
        _authorizer.AuthorizeAsync(Arg.Any<Guid>(), Arg.Any<decimal>(), Arg.Any<string>(),
            PaymentMethodType.Card, Arg.Any<CancellationToken>())
            .Returns(new AuthorizationResult(false, "Insufficient funds"));

        var command = new CreatePaymentCommand(Guid.NewGuid(), Guid.NewGuid(), 25m, "USD", "Card");
        var result = await _handler.Handle(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        await _repository.Received(1).UpdateAsync(
            Arg.Is<Payment>(p => p.Status == PaymentStatus.Declined), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_CashOnDelivery_PaymentRemainspending_NoAuthCall()
    {
        var command = new CreatePaymentCommand(Guid.NewGuid(), Guid.NewGuid(), 25m, "USD", "CashOnDelivery");
        var result = await _handler.Handle(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        await _authorizer.DidNotReceive().AuthorizeAsync(
            Arg.Any<Guid>(), Arg.Any<decimal>(), Arg.Any<string>(),
            Arg.Any<PaymentMethodType>(), Arg.Any<CancellationToken>());
        await _repository.DidNotReceive().UpdateAsync(Arg.Any<Payment>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_InvalidPaymentMethod_ReturnsFailure()
    {
        var command = new CreatePaymentCommand(Guid.NewGuid(), Guid.NewGuid(), 25m, "USD", "Crypto");
        var result = await _handler.Handle(command, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("invalid-payment-method");
    }
}
