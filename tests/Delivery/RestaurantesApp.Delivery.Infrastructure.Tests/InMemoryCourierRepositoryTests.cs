using FluentAssertions;
using RestaurantesApp.Delivery.Domain.Aggregates;
using RestaurantesApp.Delivery.Domain.Enums;
using RestaurantesApp.Delivery.Domain.ValueObjects;
using RestaurantesApp.Delivery.Infrastructure.Persistence;
using Xunit;

namespace RestaurantesApp.Delivery.Infrastructure.Tests;

public class InMemoryCourierRepositoryTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.UtcNow;

    private static Courier CreateCourier(string name = "Courier") =>
        Courier.Register(CourierId.From(Guid.NewGuid()), name, "+1-555-0001", Now);

    [Fact]
    public async Task AddAsync_ThenFindById_ReturnsCourier()
    {
        var repo = new InMemoryCourierRepository();
        var courier = CreateCourier();

        await repo.AddAsync(courier);
        var found = await repo.FindByIdAsync(courier.Id);

        found.Should().NotBeNull();
        found!.Name.Should().Be("Courier");
    }

    [Fact]
    public async Task FindByIdAsync_WhenNotFound_ReturnsNull()
    {
        var repo = new InMemoryCourierRepository();

        var result = await repo.FindByIdAsync(CourierId.From(Guid.NewGuid()));

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetByStatus_ReturnsOnlyMatchingCouriers()
    {
        var repo = new InMemoryCourierRepository();
        var available = CreateCourier("A");
        available.GoAvailable(Now);
        var offDuty = CreateCourier("B");

        await repo.AddAsync(available);
        await repo.AddAsync(offDuty);

        var availableCouriers = repo.GetByStatus(CourierStatus.Available);

        availableCouriers.Should().HaveCount(1);
        availableCouriers[0].Name.Should().Be("A");
    }

    [Fact]
    public async Task UpdateAsync_PersistsStatusChange()
    {
        var repo = new InMemoryCourierRepository();
        var courier = CreateCourier();
        await repo.AddAsync(courier);
        courier.GoAvailable(Now);

        await repo.UpdateAsync(courier);
        var updated = await repo.GetByIdAsync(courier.Id);

        updated.Status.Should().Be(CourierStatus.Available);
    }

    [Fact]
    public async Task Reset_ClearsAllCouriers()
    {
        var repo = new InMemoryCourierRepository();
        await repo.AddAsync(CreateCourier());

        repo.Reset();

        repo.GetAll().Should().BeEmpty();
    }
}
