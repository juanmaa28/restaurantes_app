namespace RestaurantesApp.Delivery.Domain.ValueObjects;

public readonly record struct CourierId(Guid Value)
{
    public static CourierId From(Guid value) => new(value);
    public override string ToString() => Value.ToString();
}
