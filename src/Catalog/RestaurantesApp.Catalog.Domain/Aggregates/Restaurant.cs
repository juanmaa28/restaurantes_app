using RestaurantesApp.BuildingBlocks.Domain;
using RestaurantesApp.Catalog.Domain.Entities;
using RestaurantesApp.Catalog.Domain.Events;
using RestaurantesApp.Catalog.Domain.ValueObjects;

namespace RestaurantesApp.Catalog.Domain.Aggregates;

public sealed class Restaurant : AggregateRoot<RestaurantId>
{
    private readonly List<Menu> _menus = [];

    public string Name { get; private set; }
    public string Address { get; private set; }
    public bool IsActive { get; private set; }
    public IReadOnlyList<Menu> Menus => _menus.AsReadOnly();

    private Restaurant() { Name = ""; Address = ""; }

    public static Restaurant Create(RestaurantId id, string name, string address)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Restaurant name is required.", nameof(name));
        if (string.IsNullOrWhiteSpace(address)) throw new ArgumentException("Address is required.", nameof(address));

        var restaurant = new Restaurant { Name = name, Address = address, IsActive = true };
        restaurant.Id = id;
        restaurant.RaiseDomainEvent(new RestaurantCreatedEvent(id, name));
        return restaurant;
    }

    public Menu AddMenu(MenuId menuId, string name)
    {
        var menu = new Menu(menuId, name);
        _menus.Add(menu);
        return menu;
    }

    public Menu GetMenu(MenuId menuId) =>
        _menus.FirstOrDefault(m => m.Id == menuId)
        ?? throw new KeyNotFoundException($"Menu {menuId} not found in restaurant {Id}.");

    public Category AddCategory(MenuId menuId, CategoryId categoryId, string name, int displayOrder)
    {
        var menu = GetMenu(menuId);
        return menu.AddCategory(categoryId, name, displayOrder);
    }

    public Category GetCategory(MenuId menuId, CategoryId categoryId) =>
        GetMenu(menuId).GetCategory(categoryId);

    public void UpdateCategory(MenuId menuId, CategoryId categoryId, string name, int displayOrder) =>
        GetMenu(menuId).GetCategory(categoryId).Update(name, displayOrder);

    public void RemoveCategory(MenuId menuId, CategoryId categoryId) =>
        GetMenu(menuId).RemoveCategory(categoryId);

    public Product AddProduct(MenuId menuId, CategoryId categoryId, ProductId productId,
        string name, string description, Money price, int displayOrder) =>
        GetMenu(menuId).GetCategory(categoryId).AddProduct(productId, name, description, price, displayOrder);

    public Product GetProduct(MenuId menuId, CategoryId categoryId, ProductId productId) =>
        GetMenu(menuId).GetCategory(categoryId).GetProduct(productId);

    public void UpdateProduct(MenuId menuId, CategoryId categoryId, ProductId productId,
        string name, string description, Money price, int displayOrder) =>
        GetMenu(menuId).GetCategory(categoryId).GetProduct(productId).Update(name, description, price, displayOrder);

    public void SetProductAvailability(MenuId menuId, CategoryId categoryId, ProductId productId, bool available) =>
        GetMenu(menuId).GetCategory(categoryId).GetProduct(productId).SetAvailability(available);

    public void RemoveProduct(MenuId menuId, CategoryId categoryId, ProductId productId) =>
        GetMenu(menuId).GetCategory(categoryId).RemoveProduct(productId);

    public void Deactivate() => IsActive = false;
}
