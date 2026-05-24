namespace RestaurantesApp.Identity.Domain.ValueObjects;

public readonly record struct UserId(Guid Value)
{
    public static UserId From(Guid value) => new(value);
    public override string ToString() => Value.ToString();
}
