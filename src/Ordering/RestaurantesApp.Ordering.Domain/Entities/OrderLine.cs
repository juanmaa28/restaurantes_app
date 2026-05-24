using RestaurantesApp.BuildingBlocks.Domain;
using RestaurantesApp.Ordering.Domain.ValueObjects;

namespace RestaurantesApp.Ordering.Domain.Entities;

public sealed class OrderLine : Entity<Guid>
{
    public Guid ProductId { get; }
    public string ProductName { get; }
    public Money UnitPrice { get; }
    public int Quantity { get; }
    public Money LineTotal => UnitPrice.Multiply(Quantity);

    internal OrderLine(Guid id, Guid productId, string productName, Money unitPrice, int quantity) : base(id)
    {
        if (string.IsNullOrWhiteSpace(productName)) throw new ArgumentException("Product name is required.", nameof(productName));
        if (quantity <= 0) throw new ArgumentException("Quantity must be positive.", nameof(quantity));
        ProductId = productId;
        ProductName = productName;
        UnitPrice = unitPrice ?? throw new ArgumentNullException(nameof(unitPrice));
        Quantity = quantity;
    }
}
