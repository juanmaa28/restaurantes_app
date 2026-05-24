using FluentAssertions;
using RestaurantesApp.Catalog.Domain.Aggregates;
using RestaurantesApp.Catalog.Domain.ValueObjects;
using RestaurantesApp.Catalog.Infrastructure.Persistence;
using Xunit;

namespace RestaurantesApp.Catalog.Infrastructure.Tests;

public class InMemoryRestaurantRepositoryTests
{
    private static Restaurant CreateRestaurant(string name = "Test Restaurant") =>
        Restaurant.Create(RestaurantId.From(Guid.NewGuid()), name, "123 Main St");

    [Fact]
    public async Task AddAsync_ThenFindById_ReturnsRestaurant()
    {
        var repo = new InMemoryRestaurantRepository();
        var restaurant = CreateRestaurant();

        await repo.AddAsync(restaurant);
        var found = await repo.FindByIdAsync(restaurant.Id);

        found.Should().NotBeNull();
        found!.Name.Should().Be("Test Restaurant");
    }

    [Fact]
    public async Task FindByIdAsync_WhenNotFound_ReturnsNull()
    {
        var repo = new InMemoryRestaurantRepository();

        var result = await repo.FindByIdAsync(RestaurantId.From(Guid.NewGuid()));

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetByIdAsync_WhenNotFound_Throws()
    {
        var repo = new InMemoryRestaurantRepository();

        var act = () => repo.GetByIdAsync(RestaurantId.From(Guid.NewGuid()));

        await act.Should().ThrowAsync<Exception>();
    }

    [Fact]
    public async Task AddAsync_DuplicateId_Throws()
    {
        var repo = new InMemoryRestaurantRepository();
        var restaurant = CreateRestaurant();
        await repo.AddAsync(restaurant);

        var act = () => repo.AddAsync(restaurant);

        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task UpdateAsync_SavesChanges()
    {
        var repo = new InMemoryRestaurantRepository();
        var restaurant = CreateRestaurant();
        await repo.AddAsync(restaurant);
        restaurant.Deactivate();

        await repo.UpdateAsync(restaurant);
        var updated = await repo.GetByIdAsync(restaurant.Id);

        updated.IsActive.Should().BeFalse();
    }

    [Fact]
    public async Task GetAll_ReturnsAllRestaurants()
    {
        var repo = new InMemoryRestaurantRepository();
        await repo.AddAsync(CreateRestaurant("A"));
        await repo.AddAsync(CreateRestaurant("B"));

        var all = repo.GetAll();

        all.Should().HaveCount(2);
    }

    [Fact]
    public async Task Reset_ClearsAllData()
    {
        var repo = new InMemoryRestaurantRepository();
        await repo.AddAsync(CreateRestaurant());

        repo.Reset();

        repo.GetAll().Should().BeEmpty();
    }
}
