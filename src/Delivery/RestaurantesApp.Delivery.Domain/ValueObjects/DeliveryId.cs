namespace RestaurantesApp.Delivery.Domain.ValueObjects;

public readonly record struct DeliveryId(Guid Value)
{
    public static DeliveryId From(Guid value) => new(value);
    public override string ToString() => Value.ToString();
}
