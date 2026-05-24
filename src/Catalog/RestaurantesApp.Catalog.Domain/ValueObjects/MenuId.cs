namespace RestaurantesApp.Catalog.Domain.ValueObjects;

public readonly record struct MenuId(Guid Value)
{
    public static MenuId New() => new(Guid.NewGuid());
    public static MenuId From(Guid value) => new(value);
    public override string ToString() => Value.ToString();
}
