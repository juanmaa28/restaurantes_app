using RestaurantesApp.BuildingBlocks.Domain;
using RestaurantesApp.Catalog.Domain.ValueObjects;

namespace RestaurantesApp.Catalog.Domain.Entities;

public sealed class Product : Entity<ProductId>
{
    public string Name { get; private set; }
    public string Description { get; private set; }
    public Money Price { get; private set; }
    public bool IsAvailable { get; private set; }
    public int DisplayOrder { get; private set; }

    private Product() { Name = ""; Description = ""; Price = null!; }

    internal Product(ProductId id, string name, string description, Money price, int displayOrder) : base(id)
    {
        Guard(name, description, price);
        Name = name;
        Description = description;
        Price = price;
        IsAvailable = true;
        DisplayOrder = displayOrder;
    }

    internal void Update(string name, string description, Money price, int displayOrder)
    {
        Guard(name, description, price);
        Name = name;
        Description = description;
        Price = price;
        DisplayOrder = displayOrder;
    }

    internal void SetAvailability(bool available) => IsAvailable = available;

    private static void Guard(string name, string description, Money price)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Product name is required.", nameof(name));
        if (price is null) throw new ArgumentNullException(nameof(price));
    }
}
