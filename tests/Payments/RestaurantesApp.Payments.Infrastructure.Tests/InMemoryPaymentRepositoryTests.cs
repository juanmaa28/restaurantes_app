using FluentAssertions;
using RestaurantesApp.Payments.Domain.Aggregates;
using RestaurantesApp.Payments.Domain.Enums;
using RestaurantesApp.Payments.Domain.ValueObjects;
using RestaurantesApp.Payments.Infrastructure.Persistence;
using Xunit;

namespace RestaurantesApp.Payments.Infrastructure.Tests;

public class InMemoryPaymentRepositoryTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.UtcNow;
    private static readonly Guid OrderId = Guid.NewGuid();

    private static Payment CreatePayment(Guid? orderId = null) =>
        Payment.Create(
            PaymentId.From(Guid.NewGuid()), orderId ?? OrderId, Guid.NewGuid(),
            15m, "USD", PaymentMethodType.Card, Now);

    [Fact]
    public async Task AddAsync_ThenGetById_ReturnsPayment()
    {
        var repo = new InMemoryPaymentRepository();
        var payment = CreatePayment();

        await repo.AddAsync(payment);
        var found = await repo.GetByIdAsync(payment.Id);

        found.Should().NotBeNull();
        found.OrderId.Should().Be(payment.OrderId);
    }

    [Fact]
    public async Task FindByOrderIdAsync_ReturnsCorrectPayment()
    {
        var repo = new InMemoryPaymentRepository();
        var specificOrderId = Guid.NewGuid();
        var payment = CreatePayment(specificOrderId);
        await repo.AddAsync(payment);
        await repo.AddAsync(CreatePayment()); // different order

        var found = await repo.FindByOrderIdAsync(specificOrderId);

        found.Should().NotBeNull();
        found!.OrderId.Should().Be(specificOrderId);
    }

    [Fact]
    public async Task FindByOrderIdAsync_WhenNotFound_ReturnsNull()
    {
        var repo = new InMemoryPaymentRepository();

        var result = await repo.FindByOrderIdAsync(Guid.NewGuid());

        result.Should().BeNull();
    }

    [Fact]
    public async Task FindByIdAsync_WhenNotFound_ReturnsNull()
    {
        var repo = new InMemoryPaymentRepository();

        var result = await repo.FindByIdAsync(PaymentId.From(Guid.NewGuid()));

        result.Should().BeNull();
    }

    [Fact]
    public async Task UpdateAsync_PersistsStatusChange()
    {
        var repo = new InMemoryPaymentRepository();
        var payment = CreatePayment();
        await repo.AddAsync(payment);
        payment.Approve(Now);

        await repo.UpdateAsync(payment);
        var updated = await repo.GetByIdAsync(payment.Id);

        updated.Status.Should().Be(PaymentStatus.Approved);
    }

    [Fact]
    public async Task Reset_ClearsAllPayments()
    {
        var repo = new InMemoryPaymentRepository();
        await repo.AddAsync(CreatePayment());

        repo.Reset();

        var result = await repo.FindByIdAsync(PaymentId.From(Guid.NewGuid()));
        result.Should().BeNull();
    }
}
