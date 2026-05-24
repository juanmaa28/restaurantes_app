using RestaurantesApp.BuildingBlocks.Domain;
using RestaurantesApp.Catalog.Domain.ValueObjects;

namespace RestaurantesApp.Catalog.Domain.Entities;

public sealed class Category : Entity<CategoryId>
{
    private readonly List<Product> _products = [];

    public string Name { get; private set; }
    public int DisplayOrder { get; private set; }
    public IReadOnlyList<Product> Products => _products.AsReadOnly();

    private Category() { Name = ""; }

    internal Category(CategoryId id, string name, int displayOrder) : base(id)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Category name is required.", nameof(name));
        Name = name;
        DisplayOrder = displayOrder;
    }

    internal void Update(string name, int displayOrder)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Category name is required.", nameof(name));
        Name = name;
        DisplayOrder = displayOrder;
    }

    internal Product AddProduct(ProductId id, string name, string description, Money price, int displayOrder)
    {
        var product = new Product(id, name, description, price, displayOrder);
        _products.Add(product);
        return product;
    }

    internal Product GetProduct(ProductId productId) =>
        _products.FirstOrDefault(p => p.Id == productId)
        ?? throw new KeyNotFoundException($"Product {productId} not found in category {Id}.");

    internal void RemoveProduct(ProductId productId)
    {
        var product = GetProduct(productId);
        _products.Remove(product);
    }
}
