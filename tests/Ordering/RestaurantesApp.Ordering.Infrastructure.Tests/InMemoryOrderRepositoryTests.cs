using FluentAssertions;
using NSubstitute;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Ordering.Domain.Aggregates;
using RestaurantesApp.Ordering.Domain.Enums;
using RestaurantesApp.Ordering.Domain.ValueObjects;
using RestaurantesApp.Ordering.Infrastructure.Persistence;
using Xunit;

namespace RestaurantesApp.Ordering.Infrastructure.Tests;

public class InMemoryOrderRepositoryTests
{
    private static Order CreateOrder()
    {
        var clock = Substitute.For<IClock>();
        clock.UtcNow.Returns(DateTimeOffset.UtcNow);
        var idGen = Substitute.For<IIdGenerator>();
        idGen.NewId().Returns(Guid.NewGuid());

        return Order.Place(
            OrderId.From(Guid.NewGuid()),
            Guid.NewGuid(),
            Guid.NewGuid(),
            PaymentMethod.Card,
            [(Guid.NewGuid(), "Margherita", Money.Of(12m), 1)],
            clock,
            idGen);
    }

    [Fact]
    public async Task AddAsync_ThenGetById_ReturnsOrder()
    {
        var repo = new InMemoryOrderRepository();
        var order = CreateOrder();

        await repo.AddAsync(order);
        var found = await repo.GetByIdAsync(order.Id);

        found.Should().NotBeNull();
        found.Status.Should().Be(OrderStatus.Pending);
    }

    [Fact]
    public async Task FindByIdAsync_WhenNotFound_ReturnsNull()
    {
        var repo = new InMemoryOrderRepository();

        var result = await repo.FindByIdAsync(OrderId.From(Guid.NewGuid()));

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetByIdAsync_WhenNotFound_Throws()
    {
        var repo = new InMemoryOrderRepository();

        var act = () => repo.GetByIdAsync(OrderId.From(Guid.NewGuid()));

        await act.Should().ThrowAsync<Exception>();
    }

    [Fact]
    public async Task AddAsync_DuplicateId_Throws()
    {
        var repo = new InMemoryOrderRepository();
        var order = CreateOrder();
        await repo.AddAsync(order);

        var act = () => repo.AddAsync(order);

        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task UpdateAsync_IncrementsVersion()
    {
        var repo = new InMemoryOrderRepository();
        var order = CreateOrder();
        await repo.AddAsync(order);

        var versionBefore = repo.GetVersion(order.Id);
        await repo.UpdateAsync(order);
        var versionAfter = repo.GetVersion(order.Id);

        versionAfter.Should().Be(versionBefore + 1);
    }

    [Fact]
    public async Task Reset_ClearsAllData()
    {
        var repo = new InMemoryOrderRepository();
        await repo.AddAsync(CreateOrder());

        repo.Reset();

        var result = await repo.FindByIdAsync(OrderId.From(Guid.NewGuid()));
        result.Should().BeNull();
    }
}
