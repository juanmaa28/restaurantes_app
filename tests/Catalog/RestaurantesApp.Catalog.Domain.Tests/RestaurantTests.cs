using FluentAssertions;
using RestaurantesApp.Catalog.Domain.Aggregates;
using RestaurantesApp.Catalog.Domain.ValueObjects;
using Xunit;

namespace RestaurantesApp.Catalog.Domain.Tests;

public class RestaurantTests
{
    private static Restaurant CreateRestaurant() =>
        Restaurant.Create(RestaurantId.From(Guid.NewGuid()), "Test Restaurant", "123 Main St");

    [Fact]
    public void Create_SetsPropertiesAndRaisesEvent()
    {
        var restaurant = CreateRestaurant();

        restaurant.Name.Should().Be("Test Restaurant");
        restaurant.Address.Should().Be("123 Main St");
        restaurant.IsActive.Should().BeTrue();
        restaurant.DomainEvents.Should().ContainSingle();
    }

    [Fact]
    public void Create_WithEmptyName_Throws()
    {
        var act = () => Restaurant.Create(RestaurantId.From(Guid.NewGuid()), "", "addr");
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void AddMenu_ThenAddCategory_ThenAddProduct_Succeeds()
    {
        var restaurant = CreateRestaurant();
        var menuId = MenuId.From(Guid.NewGuid());
        var categoryId = CategoryId.From(Guid.NewGuid());
        var productId = ProductId.From(Guid.NewGuid());

        restaurant.AddMenu(menuId, "Lunch");
        restaurant.AddCategory(menuId, categoryId, "Beverages", 1);
        var product = restaurant.AddProduct(menuId, categoryId, productId,
            "Lemonade", "Fresh", Money.Of(3.50m, "USD"), 1);

        product.Name.Should().Be("Lemonade");
        product.Price.Amount.Should().Be(3.50m);
        product.IsAvailable.Should().BeTrue();
    }

    [Fact]
    public void SetProductAvailability_TogglesIsAvailable()
    {
        var restaurant = CreateRestaurant();
        var menuId = MenuId.From(Guid.NewGuid());
        var categoryId = CategoryId.From(Guid.NewGuid());
        var productId = ProductId.From(Guid.NewGuid());

        restaurant.AddMenu(menuId, "Lunch");
        restaurant.AddCategory(menuId, categoryId, "Mains", 1);
        restaurant.AddProduct(menuId, categoryId, productId, "Burger", "Tasty", Money.Of(9.99m, "USD"), 1);

        restaurant.SetProductAvailability(menuId, categoryId, productId, false);

        restaurant.GetProduct(menuId, categoryId, productId).IsAvailable.Should().BeFalse();
    }

    [Fact]
    public void Deactivate_SetsIsActiveFalse()
    {
        var restaurant = CreateRestaurant();
        restaurant.Deactivate();
        restaurant.IsActive.Should().BeFalse();
    }
}
